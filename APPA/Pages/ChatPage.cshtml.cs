using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using APPA.BLL;
using APPA.DAL;
using System.Security.Claims;

namespace APPA.Pages;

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



    public async Task<IActionResult> OnPostChat()
    {
        if (string.IsNullOrEmpty(Query))
            return BadRequest();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var (message, sessionId) = await _taskEventService.HandleUserInput(Query, userId, SessionId);
        Result = message;
        SessionId = sessionId;
        Response.Headers["X-Session-Id"] = sessionId.ToString();

        return Partial("_ChatMessage", (Query, Result));
    }
}
