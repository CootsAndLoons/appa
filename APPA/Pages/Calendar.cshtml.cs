using APPA.BLL;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace APPA.Pages
{
    [Authorize]
    public class CalendarModel : PageModel
    {
        private readonly TaskEventService _taskEventService;

        public CalendarModel(TaskEventService taskEventService)
        {
            _taskEventService = taskEventService;
        }
        public void OnGet()
        {
        }

        public async Task<JsonResult> OnGetEventsAsync()
        {

            var events = await _taskEventService.GetTaskEvents();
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
