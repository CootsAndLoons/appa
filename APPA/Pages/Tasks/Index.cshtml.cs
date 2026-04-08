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
    public class IndexModel : PageModel
    {
        private readonly APPA.DAL.AppaContext _context;

        public IndexModel(APPA.DAL.AppaContext context)
        {
            _context = context;
        }

        public IList<Taskitem> Taskitem { get;set; } = default!;

        public async Task OnGetAsync()
        {
            Taskitem = await _context.Taskitems.ToListAsync();
        }
    }
}
