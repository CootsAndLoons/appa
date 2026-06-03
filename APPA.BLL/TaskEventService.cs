using System;
using System.Net.Http.Json;
using System.Text.Json;
using APPA.DAL;
using APPA.Domain;
using Microsoft.AspNetCore.Http;
using Microsoft.CodeAnalysis.Elfie.Serialization;
using NuGet.Common;
using Microsoft.AspNetCore.Http.Timeouts;

namespace APPA.BLL;

public class TaskEventService
{
    private readonly HttpClient _httpClient;
    private readonly TaskEventRepository _taskEventRepository;
    private readonly ChatSessionRepository _chatSessionRepository;
    private readonly EmbeddingEngine _embeddingEngine;
    public AiResponse? AiResult { get; set; }
    public TaskEventService(TaskEventRepository taskEventRepository, ChatSessionRepository chatSessionRepository, HttpClient httpClient, EmbeddingEngine embeddingEngine)
    {
        _taskEventRepository = taskEventRepository;
        _chatSessionRepository = chatSessionRepository;
        _httpClient = httpClient;
        _embeddingEngine = embeddingEngine;
    }

    public async Task<(string Message, Guid SessionId, List<ParsedTask> PendingTasks, List<TaskEvent>? QueryResults)> HandleUserInput(string input, string userId, Guid? sessionId = null)
    {
        try
        {
            // Check user session, if not create one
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
            Console.WriteLine("-------------------------------------------");
            Console.WriteLine($"This is the sesssion: {session.Messages}");
            Console.WriteLine("-------------------------------------------");

            var requestBody = new AiRequest { Prompt = input, History = session.Messages };
            var response = await _httpClient.PostAsJsonAsync("Parse/", requestBody);
            // the message which the assistant sends back
            string assistantMessage = null;

            if (response.IsSuccessStatusCode)
            {
                //when submitting the project make sure to delete this
                var raw = await response.Content.ReadAsStringAsync();
                Console.WriteLine("RAW JSON: " + raw);

                // deserialise the response and assign the message
                AiResponse result = JsonSerializer.Deserialize<AiResponse>(raw);
                assistantMessage = result.Answer.Message ?? "Empty response.";
                // this is for create tasks that need questions
                var pendingTasks = new List<ParsedTask>();
                List<TaskEvent>? queryResults = null;

                foreach (var parsed in result.Answer.ParsedTasks)
                {
                    // check if the task has questions
                    if (parsed.Questions.Count > 0)
                    {
                        pendingTasks.Add(parsed);
                        continue;
                    }
                    // tasks which don't require questions
                    var taskevent = parsed.Task;
                    switch (parsed.Objective)
                    {
                        case "CreateEvent":
                            await CreateEventFromTask(taskevent, userId);
                            break;

                        case "QueryEvent":
                            List<TaskEvent> ragResults = await _taskEventRepository.GetTasks(parsed.Task, userId);
                            List<TaskEvent> tfidfResults = await _taskEventRepository.GetTasksByTextRank(parsed.Task, userId);

                            double k = 0.60;
                            double threshold = 0.0325;
                            var scored = new List<(TaskEvent Event, double Score)>();
                            for (int i = 0; i < ragResults.Count; i++)
                            {
                                for (int j = 0; j < tfidfResults.Count; j++)
                                {
                                    if (ragResults[i].Id == tfidfResults[j].Id)
                                    {
                                        double rrfScore = 1.0 / (k + (i + 1)) + 1.0 / (k + (j + 1));
                                        if (rrfScore > threshold)
                                            scored.Add((ragResults[i], rrfScore));
                                        break;
                                    }
                                }
                            }

                            scored.Sort((a, b) => b.Score.CompareTo(a.Score));
                            // make sure to delete this as well
                            foreach (var (item, score) in scored)
                            {
                                Console.WriteLine($"{item.Title} (RRF: {score:F4})");
                            }

                            // add the scored tasks to the query results
                            queryResults = new List<TaskEvent>();
                            foreach (var (item, score) in scored)
                            {
                                queryResults.Add(item);
                            }

                            break;

                        case "Chat":
                            break;

                    }
                }


                session.Messages.Add(new Message { Role = "user", Content = input });
                session.Messages.Add(new Message { Role = "assistant", Content = assistantMessage });
                await _chatSessionRepository.UpdateAsync(session);

                return (assistantMessage, session.Id, pendingTasks, queryResults);
            }
            return ("Sorry, I couldn't process your request.", session.Id, new List<ParsedTask>(), null);
        }
        catch (Exception ex)
        {
            return ($"Error: {ex.Message}", sessionId ?? Guid.Empty, new List<ParsedTask>(), null);
        }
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

    private static string BuildSearchText(TaskItem task)
    {
        return $"Task: {task.What} " +
               $"Location: {task.Where} " +
               $"Participants: {string.Join(", ", task.Who ?? [])} " +
               $"Time: {task.StartTime:yyyy-MM-dd HH:mm} - {task.EndTime:yyyy-MM-dd HH:mm}";
    }
}
