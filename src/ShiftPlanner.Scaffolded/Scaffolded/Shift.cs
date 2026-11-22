using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class Shift
{
    public int Id { get; set; }

    public int WorkZoneId { get; set; }

    public int ShiftTypeId { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime EndsAt { get; set; }

    public int RequiredEmployees { get; set; }

    public string Status { get; set; } = null!;

    public DateTime UpdatedAt { get; set; }

    public byte[] Version { get; set; } = null!;

    public virtual ICollection<ShiftAssignment> ShiftAssignments { get; set; } = new List<ShiftAssignment>();

    public virtual ShiftType ShiftType { get; set; } = null!;

    public virtual ICollection<SwapRequest> SwapRequestCounterShifts { get; set; } = new List<SwapRequest>();

    public virtual ICollection<SwapRequest> SwapRequestShifts { get; set; } = new List<SwapRequest>();

    public virtual WorkZone WorkZone { get; set; } = null!;
}
