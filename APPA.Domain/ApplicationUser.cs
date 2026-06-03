using Microsoft.AspNetCore.Identity;
using System;
using System.Collections.Generic;
using APPA.Domain;

namespace APPA.Domain;

public class ApplicationUser : IdentityUser
{
    public ICollection<TaskEvent> TaskItems { get; set; } = new List<TaskEvent>();
}
