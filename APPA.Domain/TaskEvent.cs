using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NpgsqlTypes;

namespace APPA.Domain;

public class TaskEvent
{
    [Key]
    public int Id { get; set; }

    public string? UserId { get; set; }

    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }

    [Required]
    public string? Title { get; set; }

    [Required]
    public string? Objective { get; set; }

    public List<string?> Who { get; set; }

    public string? Where { get; set; }

    public DateTime? StartTime { get; set; }
    public DateTime? EndTime { get; set; }
    public bool IsCompleted { get; set; }
    public Pgvector.Vector? Embedding { get; set; }
    public NpgsqlTsVector? SearchVector { get; set; }
}
