using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class StaffingRequirement
{
    public int Id { get; set; }

    public int WorkZoneId { get; set; }

    public int RoleId { get; set; }

    public int MinEmployees { get; set; }

    public virtual Role Role { get; set; } = null!;

    public virtual WorkZone WorkZone { get; set; } = null!;
}
