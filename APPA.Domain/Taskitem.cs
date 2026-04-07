using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using APPA.Domain;

namespace APPA.Domain;

public class TaskItem
{
    [Key]
    public int Id { get; set; }
    
    public string? UserId { get; set; }
    
    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }
    
    [Required]
    public string Title { get; set; } = null!;
    
    public string? Description { get; set; }
    public DateTime? StartTime { get; set; }
    public DateTime? DueTime { get; set; }
    public string? Location { get; set; }
    public bool IsCompleted { get; set; }
}