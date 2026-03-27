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
    public class DeleteModel : PageModel
    {
        private readonly APPA.DAL.AppaContext _context;

        public DeleteModel(APPA.DAL.AppaContext context)
        {
            _context = context;
        }

        [BindProperty]
        public Taskitem Taskitem { get; set; } = default!;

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

        public async Task<IActionResult> OnPostAsync(int? id)
        {
            if (id == null)
            {
                return NotFound();
            }

            var taskitem = await _context.Taskitems.FindAsync(id);
            if (taskitem != null)
            {
                Taskitem = taskitem;
                _context.Taskitems.Remove(Taskitem);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("./Index");
        }
    }
}
