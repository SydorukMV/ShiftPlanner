using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class WorkZone
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public string? Description { get; set; }

    public virtual ICollection<Shift> Shifts { get; set; } = new List<Shift>();

    public virtual ICollection<StaffingRequirement> StaffingRequirements { get; set; } = new List<StaffingRequirement>();
}
