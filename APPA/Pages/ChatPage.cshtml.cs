using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using APPA.BLL;
using APPA.DAL;
using APPA.Domain;
using System.Security.Claims;
using System.Text.Json;

namespace APPA.Pages;

public class QuestionPromptModel
{
    public string QuestionText { get; set; }
    public string FieldName { get; set; }
    public string InputType { get; set; }
    public string Placeholder { get; set; }

    public static string GetInputType(string fieldName)
    {
        switch (fieldName)
        {
            case "start_time":
                return "datetime-local";
            case "end_time":
                return "datetime-local";
            default:
                return "text";
        }
    }

    public static string GetPlaceholder(string fieldName)
    {
        switch (fieldName)
        {
            case "start_time":
                return "Select start date and time";
            case "end_time":
                return "Select end date and time";
            case "what":
                return "Describe the event";
            case "where":
                return "Enter location";
            case "who":
                return "Enter participants (comma-separated)";
            default:
                return "Enter your answer";

        }
    }
}

public class ChatPageModel : PageModel
{
    private readonly TaskEventService _taskEventService;
    private readonly ChatSessionRepository _chatSessionRepository;

    public ChatPageModel(TaskEventService taskEventService, ChatSessionRepository chatSessionRepository)
    {
        _taskEventService = taskEventService;
        _chatSessionRepository = chatSessionRepository;
    }

    [BindProperty]
    public string Query { get; set; }
    public string? Result { get; set; }
    [BindProperty]
    public Guid? SessionId { get; set; }
    [BindProperty]
    public string? FieldName { get; set; }

    public async Task OnGet()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId != null)
        {
            var sessions = await _chatSessionRepository.GetByUserIdAsync(userId);
            if (sessions.Count > 0)
                SessionId = sessions[0].Id;
        }
    }

    public async Task<IActionResult> OnPostNewSession()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var session = await _chatSessionRepository.CreateAsync(userId);
        return new JsonResult(new { sessionId = session.Id });
    }

    public async Task<IActionResult> OnGetSessions()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var sessions = await _chatSessionRepository.GetByUserIdAsync(userId);
        var result = sessions.Select(s => new
        {
            id = s.Id,
            title = s.Title ?? (s.Messages.Count > 0 ? Truncate(s.Messages[0].Content, 30) : "New Chat"),
            updatedAt = s.UpdatedAt
        });
        return new JsonResult(result);
    }

    public async Task<IActionResult> OnGetSession(Guid sessionId)
    {
        var session = await _chatSessionRepository.GetByIdAsync(sessionId);
        if (session == null)
            return NotFound();

        var messages = session.Messages.Select(m => new
        {
            role = m.Role,
            content = m.Content
        });
        return new JsonResult(new { sessionId = session.Id, messages });
    }

    private static string Truncate(string? text, int maxLength)
    {
        if (string.IsNullOrEmpty(text)) return "New Chat";
        return text.Length <= maxLength ? text : text[..maxLength] + "...";
    }

    public async Task<IActionResult> OnPostChat()
    {
        if (string.IsNullOrEmpty(Query))
            return BadRequest();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var (message, sessionId, pendingTasks, queryResults) = await _taskEventService.HandleUserInput(Query, userId, SessionId);
        Result = message;
        SessionId = sessionId;
        Response.Headers["X-Session-Id"] = sessionId.ToString();

        if (pendingTasks.Count > 0)
        {
            TempData["PendingTasks"] = JsonSerializer.Serialize(pendingTasks);
            TempData["CurrentTaskIndex"] = 0;
            TempData["CurrentQuestionIndex"] = 0;

            var firstQuestion = pendingTasks[0].Questions[0];
            var model = new QuestionPromptModel
            {
                QuestionText = firstQuestion.Message,
                FieldName = firstQuestion.Field,
                InputType = QuestionPromptModel.GetInputType(firstQuestion.Field),
                Placeholder = QuestionPromptModel.GetPlaceholder(firstQuestion.Field)
            };
            return Partial("_QuestionPrompt", model);
        }

        return Partial("_ChatMessage", (Query, Result, queryResults));
    }

    public async Task<IActionResult> OnPostAnswer()
    {
        if (string.IsNullOrEmpty(Query) || string.IsNullOrEmpty(FieldName))
            return BadRequest();

        var pendingJson = TempData["PendingTasks"] as string;
        if (string.IsNullOrEmpty(pendingJson))
            return BadRequest("No pending tasks.");

        var pendingTasks = JsonSerializer.Deserialize<List<ParsedTask>>(pendingJson);
        var taskIndex = Convert.ToInt32(TempData["CurrentTaskIndex"] ?? 0);
        var questionIndex = Convert.ToInt32(TempData["CurrentQuestionIndex"] ?? 0);

        var currentTask = pendingTasks[taskIndex];
        ApplyAnswer(currentTask.Task, FieldName, Query);

        questionIndex++;

        if (questionIndex < currentTask.Questions.Count)
        {
            TempData["PendingTasks"] = JsonSerializer.Serialize(pendingTasks);
            TempData["CurrentTaskIndex"] = taskIndex;
            TempData["CurrentQuestionIndex"] = questionIndex;

            var nextQuestion = currentTask.Questions[questionIndex];
            return Partial("_QuestionPrompt", new QuestionPromptModel
            {
                QuestionText = nextQuestion.Message,
                FieldName = nextQuestion.Field,
                InputType = QuestionPromptModel.GetInputType(nextQuestion.Field),
                Placeholder = QuestionPromptModel.GetPlaceholder(nextQuestion.Field)
            });
        }

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (currentTask.Objective == "CreateEvent")
        {
            await _taskEventService.CreateEventFromTask(currentTask.Task, userId);
        }

        taskIndex++;

        if (taskIndex < pendingTasks.Count)
        {
            TempData["PendingTasks"] = JsonSerializer.Serialize(pendingTasks);
            TempData["CurrentTaskIndex"] = taskIndex;
            TempData["CurrentQuestionIndex"] = 0;

            var nextTask = pendingTasks[taskIndex];
            var nextQuestion = nextTask.Questions[0];
            return Partial("_QuestionPrompt", new QuestionPromptModel
            {
                QuestionText = nextQuestion.Message,
                FieldName = nextQuestion.Field,
                InputType = QuestionPromptModel.GetInputType(nextQuestion.Field),
                Placeholder = QuestionPromptModel.GetPlaceholder(nextQuestion.Field)
            });
        }

        return Partial("_QuestionComplete", "Your event has been created successfully!");
    }

    private static void ApplyAnswer(TaskItem task, string fieldName, string answer)
    {
        switch (fieldName)
        {
            case "what":
                task.What = answer;
                break;
            case "where":
                task.Where = answer;
                break;
            case "who":
                task.Who = answer.Split(',', StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries).ToList();
                break;
            case "start_time":
                if (DateTime.TryParse(answer, out var start))
                    task.StartTime = start;
                break;
            case "end_time":
                if (DateTime.TryParse(answer, out var end))
                    task.EndTime = end;
                break;
        }
    }
}
