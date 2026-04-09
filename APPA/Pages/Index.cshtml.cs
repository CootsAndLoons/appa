using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using APPA.BLL;
using System.Security.Claims;

namespace APPA.Pages;

public class IndexModel : PageModel
{
    private readonly TaskEventService _taskEventService;

    public IndexModel(TaskEventService taskEventService)
    {
        _taskEventService = taskEventService;
    }

    [BindProperty]
    public string Query { get; set; }
    public string? Result { get; set; }
    
    public void OnGet()
    {

    }
    
    public async Task<IActionResult> OnPost()
    {
        if (string.IsNullOrEmpty(Query))
            return Page();

        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        Result = await _taskEventService.HandleUserInput(Query, userId);

        return Page();
    }
}
