using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using APPA.DAL;
using APPA.Domain;

namespace APPA.Pages.Tasks
{
    public class CreateModel : PageModel
    {
        private readonly APPA.DAL.AppaContext _context;

        public CreateModel(APPA.DAL.AppaContext context)
        {
            _context = context;
        }

        public IActionResult OnGet()
        {
            return Page();
        }

        [BindProperty]
        public TaskItem Taskitem { get; set; } = default!;

        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            _context.Taskitems.Add(Taskitem);
            await _context.SaveChangesAsync();

            return RedirectToPage("./Index");
        }
    }
}
