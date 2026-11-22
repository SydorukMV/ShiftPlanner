using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class Unavailability
{
    public int Id { get; set; }

    public int EmployeeId { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public string Reason { get; set; } = null!;

    public virtual Employee Employee { get; set; } = null!;
}
