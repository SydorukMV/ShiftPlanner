using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class ShiftAssignment
{
    public int ShiftId { get; set; }

    public int EmployeeId { get; set; }

    public DateTime AssignedAt { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual Shift Shift { get; set; } = null!;
}
