using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using APPA.Domain;

namespace APPA.DAL;

public partial class AppaContext : DbContext
{
    public AppaContext(DbContextOptions<AppaContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Taskitem> Taskitems { get; set; }

}
