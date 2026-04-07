using System.Threading.Tasks;
using APPA.DAL;
using APPA.Domain;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace APPA
{
    public class DbTestModel : PageModel
    {
        private readonly AppaContext _context;

        public DbTestModel(AppaContext context)
        {
            _context = context;
        }

        [BindProperty]
        public TaskItem Taskitem { get; set; }

        public void OnGet()
        {
        }
        // I know that this logic has to be inside the DAL, dw
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            // Convert DateTime to UTC for PostgreSQL compatibility
            if (Taskitem.DueTime.HasValue)
            {
                Taskitem.DueTime = DateTime.SpecifyKind(Taskitem.DueTime.Value, DateTimeKind.Utc);
            }

            _context.Taskitems.Add(Taskitem);
            await _context.SaveChangesAsync();

            return RedirectToPage();
        }
    }
}
