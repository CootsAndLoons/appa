using APPA.BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace APPA.Pages
{
    [Authorize]
    public class CalendarModel : PageModel
    {
        private readonly TaskEventService _taskEventService;
        private string userId {  get; set; }

        public CalendarModel(TaskEventService taskEventService)
        {
            _taskEventService = taskEventService;
        }
        public void OnGet()
        {
        }

        public async Task<JsonResult> OnGetEventsAsync()
        {
            userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            var events = await _taskEventService.GetTasksForCalendar(userId);
            var fcEvents = events.Select(e => new
            {
                id = e.Id,
                title = e.Title,
                start = e.StartTime?.ToString("o"),
                end = e.EndTime?.ToString("o"),
                extendedProps = new
                {
                    who = e.Who,
                    where = e.Where
                }
            });

            return new JsonResult(fcEvents);
        }
    }
}
