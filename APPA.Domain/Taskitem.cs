using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace APPA.Domain;

public partial class Taskitem
{
    public int Id { get; set; }
    [Required]
    public string Title { get; set; } = null!;
    [Required]
    public string Description { get; set; } = null!;
    [Required]
    public DateTime? DueTime { get; set; }
}
