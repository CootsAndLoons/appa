using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using APPA.Domain;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace APPA.DAL;

public partial class AppaContext : IdentityDbContext
{
    public AppaContext(DbContextOptions<AppaContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Taskitem> Taskitems { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
    }

}
