using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using APPA.BLL;
using APPA.Domain;
using System.Security.Claims;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;

namespace APPA.Pages;

public class DeferredResultDto
{
    public string Objective { get; set; }
    public string Message { get; set; }
    public List<DeferredEventDto>? Events { get; set; }
    public bool IsDeleteCandidate { get; set; }
}

public class DeferredEventDto
{
    public int Id { get; set; }
    public string? Title { get; set; }
    public string? Where { get; set; }
    public List<string?>? Who { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
}

[Authorize]
public class ChatPageModel : PageModel
{
    private readonly TaskEventService _taskEventService;
    private readonly QuestionFlowService _questionFlowService;

    public ChatPageModel(TaskEventService taskEventService, QuestionFlowService questionFlowService)
    {
        _taskEventService = taskEventService;
        _questionFlowService = questionFlowService;
    }

    [BindProperty]
    public string Query { get; set; }
    public string? Result { get; set; }
    [BindProperty]
    public Guid? SessionId { get; set; }
    [BindProperty]
    public string? FieldName { get; set; }
    [BindProperty]
    public int? DeleteEventId { get; set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostNewSession()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var session = await _taskEventService.CreateSession(userId);
        return new JsonResult(new { sessionId = session.Id });
    }

    public async Task<IActionResult> OnPostDeleteSession(Guid sessionId)
    {
        await _taskEventService.DeleteSession(sessionId);
        return new JsonResult(new { success = true });
    }

    public async Task<IActionResult> OnGetSessions()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        var sessions = await _taskEventService.GetSessionsByUser(userId);
        var result = sessions.Select(s => new
        {
            id = s.Id,
            title = s.Title ?? (s.Messages.Count > 0 ? Truncate(s.Messages[0].Content, 22) : "New Chat"),
            updatedAt = s.UpdatedAt
        });
        return new JsonResult(result);
    }

    public async Task<IActionResult> OnGetSession(Guid sessionId)
    {
        var session = await _taskEventService.GetSession(sessionId);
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
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        if (userId == null)
            return Unauthorized();

        if (string.IsNullOrEmpty(Query))
            return BadRequest();

        var (message, sessionId, pendingTasks, results) = await _taskEventService.HandleUserInput(Query, userId, SessionId);
        Result = message;
        SessionId = sessionId;
        Response.Headers["X-Session-Id"] = sessionId.ToString();

        if (pendingTasks.Count > 0)
        {
            TempData["PendingTasks"] = JsonSerializer.Serialize(pendingTasks);
            TempData["CurrentTaskIndex"] = 0;
            TempData["CurrentQuestionIndex"] = 0;

            if (results.Count > 0)
                TempData["DeferredResults"] = JsonSerializer.Serialize(ToDeferredDtos(results));

            var model = _questionFlowService.BuildPromptModel(pendingTasks[0].Questions[0]);
            return Partial("_QuestionPrompt", model);
        }

        return Partial("_ChatMessage", (Query, Result, results));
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
        await _questionFlowService.ApplyAnswerAsync(currentTask.Task, FieldName, Query);

        var state = _questionFlowService.AdvanceQuestion(pendingTasks, taskIndex, questionIndex);

        if (state.CompletedTask != null)
        {
            var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            if (state.CompletedTask.Objective == "CreateEvent")
                await _taskEventService.CreateEventFromTask(state.CompletedTask.Task, userId);
        }

        if (!state.IsComplete)
        {
            TempData["PendingTasks"] = JsonSerializer.Serialize(pendingTasks);
            TempData["CurrentTaskIndex"] = state.TaskIndex;
            TempData["CurrentQuestionIndex"] = state.QuestionIndex;

            var model = _questionFlowService.BuildPromptModel(state.NextQuestion);
            return Partial("_QuestionPrompt", model);
        }

        if (SessionId.HasValue && state.CompletedTask != null)
        {
            var task = state.CompletedTask.Task;
            var summary = $"Created event: {task.What} at {task.Where}, {task.StartTime:yyyy-MM-dd HH:mm} - {task.EndTime:yyyy-MM-dd HH:mm}";
            if (task.Who != null && task.Who.Count > 0)
                summary += $" with {string.Join(", ", task.Who)}";

            await _taskEventService.AppendToSession(SessionId.Value, "assistant", summary);
        }

        var deferredJson = TempData["DeferredResults"] as string;
        if (!string.IsNullOrEmpty(deferredJson))
        {
            var dtos = JsonSerializer.Deserialize<List<DeferredResultDto>>(deferredJson);
            var results = FromDeferredDtos(dtos);
            return Partial("_ChatMessage", ("", "Your event has been created successfully!", results));
        }

        return Partial("_QuestionComplete", "Your event has been created successfully!");
    }

    public async Task<IActionResult> OnPostConfirmDelete()
    {
        if (!DeleteEventId.HasValue)
            return BadRequest();

        await _taskEventService.ConfirmDelete(DeleteEventId.Value);

        if (SessionId.HasValue)
            await _taskEventService.AppendToSession(SessionId.Value, "assistant", "Event deleted successfully.");

        return Partial("_QuestionComplete", "Event deleted successfully.");
    }

    private static List<DeferredResultDto> ToDeferredDtos(List<OperationResult> results)
    {
        return results.Select(r =>
        {
            var events = (r.MatchedEvents ?? r.DeleteCandidates)?
                .Select(e => new DeferredEventDto
                {
                    Id = e.Id,
                    Title = e.Title,
                    Where = e.Where,
                    Who = e.Who,
                    StartTime = e.StartTime,
                    EndTime = e.EndTime
                }).ToList();

            return new DeferredResultDto
            {
                Objective = r.Objective,
                Message = r.Message,
                Events = events,
                IsDeleteCandidate = r.DeleteCandidates != null
            };
        }).ToList();
    }

    private static List<OperationResult> FromDeferredDtos(List<DeferredResultDto> dtos)
    {
        return dtos.Select(d =>
        {
            var events = d.Events?.Select(e => new TaskEvent
            {
                Id = e.Id,
                Title = e.Title,
                Where = e.Where,
                Who = e.Who ?? new List<string?>(),
                StartTime = e.StartTime,
                EndTime = e.EndTime
            }).ToList();

            return new OperationResult
            {
                Objective = d.Objective,
                Message = d.Message,
                MatchedEvents = d.IsDeleteCandidate ? null : events,
                DeleteCandidates = d.IsDeleteCandidate ? events : null
            };
        }).ToList();
    }
}
