using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;
using APPA.Domain;

namespace APPA.DAL;

public partial class AppaContext : DbContext
{
    public AppaContext()
    {
    }

    public AppaContext(DbContextOptions<AppaContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Taskitem> Taskitems { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
#warning To protect potentially sensitive information in your connection string, you should move it out of source code. You can avoid scaffolding the connection string by using the Name= syntax to read it from configuration - see https://go.microsoft.com/fwlink/?linkid=2131148. For more guidance on storing connection strings, see https://go.microsoft.com/fwlink/?LinkId=723263.
        => optionsBuilder.UseNpgsql("Host=localhost;Port=5432;Database=APPA;Username=wzebe;Password=REMOVED");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasPostgresEnum("status_type", new[] { "pending", "in_progress", "completed" });

        modelBuilder.Entity<Taskitem>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("taskitem_pkey");

            entity.ToTable("taskitem");

            entity.HasIndex(e => e.Description, "taskitem_description_key").IsUnique();

            entity.Property(e => e.Id).HasColumnName("id");
            entity.Property(e => e.Description)
                .HasMaxLength(255)
                .HasColumnName("description");
            entity.Property(e => e.DueTime)
                .HasDefaultValueSql("CURRENT_TIMESTAMP")
                .HasColumnName("due_time");
            entity.Property(e => e.Title)
                .HasMaxLength(100)
                .HasColumnName("title");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
