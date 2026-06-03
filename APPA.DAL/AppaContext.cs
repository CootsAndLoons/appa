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

    public virtual DbSet<TaskEvent> TaskEvent { get; set; }
    public virtual DbSet<ApplicationUser> ApplicationUsers { get; set; }
    public virtual DbSet<ChatSession> ChatSessions { get; set; }
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasPostgresExtension("vector");
        builder.Entity<TaskEvent>()
            .HasOne(e => e.User);

        builder.Entity<ChatSession>()
            .HasOne(s => s.User);

        builder.Entity<ChatSession>()
            .OwnsMany(s => s.Messages, m =>
            {
                m.ToJson();
            });
    }

}
