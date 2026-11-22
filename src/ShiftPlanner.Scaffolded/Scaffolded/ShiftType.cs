using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class ShiftType
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public TimeOnly StartTime { get; set; }

    public int DurationHours { get; set; }

    public virtual ICollection<Shift> Shifts { get; set; } = new List<Shift>();
}
