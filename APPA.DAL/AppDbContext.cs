using Microsoft.EntityFrameworkCore;
using System;
using System.Collections.Generic;
using System.Text;

namespace APPA.DAL
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContext<AppDbContext> options) : base(options) { }
    }
}
