using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using APPA.BLL;
using System.Security.Claims;

namespace APPA.Pages;

public class ChatPageModel : PageModel
{
    private readonly TaskEventService _taskEventService;

    public ChatPageModel(TaskEventService taskEventService)
    {
        _taskEventService = taskEventService;
    }

    [BindProperty]
    public string Query { get; set; }
    
    
    public void OnGet()
    {

    }
    
    public async Task<IActionResult> OnPostChat()
    {
        if (string.IsNullOrEmpty(Query))
            return BadRequest();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        var result = await _taskEventService.HandleUserInput(Query, userId);

        return Partial("_ChatMessage", (Query, result));
    }
}
