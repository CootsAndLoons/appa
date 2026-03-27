using System;
using System.Collections.Generic;

namespace APPA.Domain;

public partial class Taskitem
{
    public int Id { get; set; }

    public string Title { get; set; } = null!;

    public string Description { get; set; } = null!;

    public DateTime? DueTime { get; set; }
}
