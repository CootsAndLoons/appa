using System;
using System.Net.Http.Json;
using System.Text.Json;
using APPA.DAL;
using APPA.Domain;

namespace APPA.BLL;

public class TaskEventService
{
    private readonly HttpClient _httpClient;
    private readonly TaskEventRepository _taskEventRepository;
    private readonly ChatSessionRepository _chatSessionRepository;
    private readonly EmbeddingEngine _embeddingEngine;
    private readonly RankingService _rankingService;

    public TaskEventService(
        TaskEventRepository taskEventRepository,
        ChatSessionRepository chatSessionRepository,
        HttpClient httpClient,
        EmbeddingEngine embeddingEngine,
        RankingService rankingService)
    {
        _taskEventRepository = taskEventRepository;
        _chatSessionRepository = chatSessionRepository;
        _httpClient = httpClient;
        _embeddingEngine = embeddingEngine;
        _rankingService = rankingService;
    }

    public async Task<(string Message, Guid SessionId, List<ParsedTask> PendingTasks, List<OperationResult> Results)> HandleUserInput(string input, string userId, Guid? sessionId = null)
    {
        try
        {
            ChatSession session;
            if (sessionId.HasValue)
            {
                session = await _chatSessionRepository.GetByIdAsync(sessionId.Value)
                    ?? await _chatSessionRepository.CreateAsync(userId);
            }
            else
            {
                session = await _chatSessionRepository.CreateAsync(userId);
            }

            var requestBody = new AiRequest { Prompt = input, History = session.Messages };
            var response = await _httpClient.PostAsJsonAsync("Parse/", requestBody);

            if (!response.IsSuccessStatusCode)
                return ("Sorry, I couldn't process your request.", session.Id, new List<ParsedTask>(), new List<OperationResult>());

            var raw = await response.Content.ReadAsStringAsync();
            AiResponse result = JsonSerializer.Deserialize<AiResponse>(raw);
            string assistantMessage = result.Answer.Message ?? "Empty response.";

            var pendingTasks = new List<ParsedTask>();
            var results = new List<OperationResult>();

            foreach (var parsed in result.Answer.ParsedTasks)
            {
                if (parsed.Questions.Count > 0)
                {
                    pendingTasks.Add(parsed);
                    continue;
                }

                switch (parsed.Objective)
                {
                    case "CreateEvent":
                        await CreateEventFromTask(parsed.Task, userId);
                        results.Add(new OperationResult
                        {
                            Objective = "CreateEvent",
                            Message = $"Created: {parsed.Task.What}"
                        });
                        break;

                    case "QueryEvent":
                        var queryResults = await QueryEvents(parsed.Task, userId);
                        results.Add(new OperationResult
                        {
                            Objective = "QueryEvent",
                            Message = $"Found {queryResults.Count} event(s)",
                            MatchedEvents = queryResults
                        });
                        break;

                    case "UpdateEvent":
                        results.Add(await UpdateEvent(parsed.Task, userId));
                        break;

                    case "DeleteEvent":
                        results.Add(await FindDeleteCandidates(parsed.Task, userId));
                        break;

                    case "Chat":
                        break;
                }
            }

            session.Messages.Add(new Message { Role = "user", Content = input });
            session.Messages.Add(new Message { Role = "assistant", Content = assistantMessage });

            if (results.Count > 0)
            {
                var payload = new
                {
                    type = "operation_results",
                    results = results.Select(r => new
                    {
                        objective = r.Objective,
                        message = r.Message,
                        events = (r.MatchedEvents ?? r.DeleteCandidates)?.Select(e => new
                        {
                            title = e.Title,
                            where_ = e.Where,
                            who = e.Who,
                            startTime = e.StartTime?.ToString("MMM dd, yyyy h:mm tt"),
                            endTime = e.EndTime?.ToString("h:mm tt")
                        })
                    })
                };
                session.Messages.Add(new Message { Role = "assistant", Content = JsonSerializer.Serialize(payload) });
            }

            await _chatSessionRepository.UpdateAsync(session);

            return (assistantMessage, session.Id, pendingTasks, results);
        }
        catch (Exception ex)
        {
            return ($"Error: {ex.Message}", sessionId ?? Guid.Empty, new List<ParsedTask>(), new List<OperationResult>());
        }
    }

    private async Task<List<TaskEvent>> QueryEvents(TaskItem task, string userId)
    {
        List<TaskEvent> vectorResults = await _taskEventRepository.GetTasks(task, userId);
        List<TaskEvent> textResults = await _taskEventRepository.GetTasksByTextRank(task, userId);
        return _rankingService.FuseResults(vectorResults, textResults);
    }

    private async Task<List<TaskEvent>> FindByTitle(TaskItem task, string userId)
    {
        var searchOnly = new TaskItem { What = task.What };
        List<TaskEvent> vectorResults = await _taskEventRepository.GetTasks(searchOnly, userId);
        List<TaskEvent> textResults = await _taskEventRepository.GetTasksByTextRank(searchOnly, userId);
        return _rankingService.FuseResults(vectorResults, textResults);
    }

    private async Task<OperationResult> UpdateEvent(TaskItem task, string userId)
    {
        var matches = await FindByTitle(task, userId);
        if (matches.Count == 0)
            return new OperationResult
            {
                Objective = "UpdateEvent",
                Message = "I couldn't find an event matching that description."
            };

        var target = matches[0];
        if (!string.IsNullOrWhiteSpace(task.What)) target.Title = task.What;
        if (!string.IsNullOrWhiteSpace(task.Where)) target.Where = task.Where;
        if (task.Who != null && task.Who.Count > 0) target.Who = task.Who;
        if (task.StartTime.HasValue) target.StartTime = DateTime.SpecifyKind(task.StartTime.Value, DateTimeKind.Utc);
        if (task.EndTime.HasValue) target.EndTime = DateTime.SpecifyKind(task.EndTime.Value, DateTimeKind.Utc);

        var searchText = BuildSearchText(task);
        target.Embedding = new Pgvector.Vector(await _embeddingEngine.Embed(searchText));
        target.SearchVector = await _taskEventRepository.ComputeSearchVectorAsync(searchText);

        await _taskEventRepository.UpdateAsync(target);

        return new OperationResult
        {
            Objective = "UpdateEvent",
            Message = $"Updated: {target.Title}",
            MatchedEvents = new List<TaskEvent> { target }
        };
    }

    private async Task<OperationResult> FindDeleteCandidates(TaskItem task, string userId)
    {
        var matches = await FindByTitle(task, userId);
        if (matches.Count == 0)
            return new OperationResult
            {
                Objective = "DeleteEvent",
                Message = "I couldn't find an event matching that description."
            };

        return new OperationResult
        {
            Objective = "DeleteEvent",
            Message = "Are you sure you want to delete this event?",
            DeleteCandidates = matches.Take(1).ToList()
        };
    }

    public async Task ConfirmDelete(int eventId)
    {
        await _taskEventRepository.DeleteAsync(eventId);
    }

    public async Task CreateEventFromTask(TaskItem task, string userId)
    {
        var searchText = BuildSearchText(task);
        var newtask = new TaskEvent
        {
            UserId = userId,
            Title = task.What,
            Objective = "CreateEvent",
            Who = task.Who ?? [],
            Where = task.Where,
            StartTime = task.StartTime.HasValue ? DateTime.SpecifyKind(task.StartTime.Value, DateTimeKind.Utc) : DateTime.UtcNow,
            EndTime = task.EndTime.HasValue ? DateTime.SpecifyKind(task.EndTime.Value, DateTimeKind.Utc) : DateTime.UtcNow.AddHours(2),
            IsCompleted = false,
            Embedding = new Pgvector.Vector(await _embeddingEngine.Embed(searchText)),
            SearchVector = await _taskEventRepository.ComputeSearchVectorAsync(searchText)
        };
        await _taskEventRepository.AddAsync(newtask);
    }

    public async Task<List<TaskEvent>> GetTasksForCalendar(string userId)
    {
        return await _taskEventRepository.GetTasksForCalendar(userId);
    }

    public async Task<ChatSession> CreateSession(string userId)
    {
        return await _chatSessionRepository.CreateAsync(userId);
    }

    public async Task<List<ChatSession>> GetSessionsByUser(string userId)
    {
        return await _chatSessionRepository.GetByUserIdAsync(userId);
    }

    public async Task<ChatSession?> GetSession(Guid sessionId)
    {
        return await _chatSessionRepository.GetByIdAsync(sessionId);
    }

    public async Task DeleteSession(Guid sessionId)
    {
        await _chatSessionRepository.DeleteAsync(sessionId);
    }

    public async Task AppendToSession(Guid sessionId, string role, string content)
    {
        var session = await _chatSessionRepository.GetByIdAsync(sessionId);
        if (session == null)
            return;

        session.Messages.Add(new Message { Role = role, Content = content });
        await _chatSessionRepository.UpdateAsync(session);
    }

    private static string BuildSearchText(TaskItem task)
    {
        return $"Task: {task.What} " +
               $"Location: {task.Where} " +
               $"Participants: {string.Join(", ", task.Who ?? [])} " +
               $"Time: {task.StartTime:yyyy-MM-dd HH:mm} - {task.EndTime:yyyy-MM-dd HH:mm}";
    }
}
