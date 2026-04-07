using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using APPA.DAL;
using APPA.Domain;

namespace APPA.Pages.Tasks
{
    public class DetailsModel : PageModel
    {
        private readonly APPA.DAL.AppaContext _context;

        public DetailsModel(APPA.DAL.AppaContext context)
        {
            _context = context;
        }

        public TaskItem Taskitem { get; set; } = default!;

        public async Task<IActionResult> OnGetAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var taskitem = await _context.Taskitems.FirstOrDefaultAsync(m => m.Id == id);

            if (taskitem is not null)
            {
                Taskitem = taskitem;

                return Page();
            }

            return NotFound();
        }
    }
}
