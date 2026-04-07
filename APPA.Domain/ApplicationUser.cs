using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using APPA.Domain;

namespace APPA.Domain;

public class ApplicationUser : IdentityUser
{
    public string? Name { get; set; }
    public DateTime Birthday { get; set; }
    public string City { get; set; }
    public string Gender { get; set; }
    public ICollection<TaskItem> TaskItems { get; set; } = new List<TaskItem>();
}
