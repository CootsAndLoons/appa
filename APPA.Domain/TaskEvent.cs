using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace APPA.Domain;

public class TaskEvent
{
    [Key]
    public int Id { get; set; }

    public string? UserId { get; set; }

    [ForeignKey("UserId")]
    public ApplicationUser? User { get; set; }

    [Required]
    public string What { get; set; }

    [Required]
    public string Objective { get; set; }

    public string? Who { get; set; }

    public string? Where { get; set; }

    public string? When { get; set; } //no longer in DB needs change

    public bool IsCompleted { get; set; }

    public DateTime StartTime { get; set; }

    public DateTime EndTime {  get; set; }
}
