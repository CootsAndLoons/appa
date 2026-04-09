using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using APPA.DAL;
using APPA.Domain;
using Microsoft.AspNetCore.Identity;

namespace APPA.Pages.Tasks
{
    public class CreateModel : PageModel
    {
        private readonly APPA.DAL.AppaContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public CreateModel(APPA.DAL.AppaContext context, UserManager<ApplicationUser>userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public IActionResult OnGet()
        {
            return Page();
        }

        [BindProperty]
        public Events Taskitem { get; set; } = default!;

        // For more information, see https://aka.ms/RazorPagesCRUD.
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }
            var user = await _userManager.GetUserAsync(User);
            Taskitem.UserId = user.Id;

            _context.Taskitems.Add(Taskitem);
            await _context.SaveChangesAsync();

            return RedirectToPage("./Index");
        }
    }
}
