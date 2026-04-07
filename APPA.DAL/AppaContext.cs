using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using APPA.Domain;
using APPA.DAL;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using System.Diagnostics;

namespace APPA.DAL;

public partial class AppaContext : IdentityDbContext<ApplicationUser>
{
    public AppaContext(DbContextOptions<AppaContext> options)
        : base(options)
    {
    }

    public virtual DbSet<TaskItem> Taskitems { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<TaskItem>()
            .HasOne(e => e.User);
    }

}
