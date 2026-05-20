using APPA.BLL;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;
using static Microsoft.EntityFrameworkCore.DbLoggerCategory;

namespace APPA.Pages
{
    public class LandingPageModel : PageModel
    {
        private readonly TaskEventService _taskEventService;

        public LandingPageModel(TaskEventService taskEventService)
        {
            _taskEventService = taskEventService;
        }

        [BindProperty]
        public string Query { get; set; }

        public void OnGet()
        {
        }

    }
}
