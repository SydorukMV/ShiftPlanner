using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class SwapRequest
{
    public int Id { get; set; }

    public string Type { get; set; } = null!;

    public int ShiftId { get; set; }

    public int FromEmployeeId { get; set; }

    public int ToEmployeeId { get; set; }

    public int? CounterShiftId { get; set; }

    public string Status { get; set; } = null!;

    public string? Comment { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? DecidedAt { get; set; }

    public virtual Shift? CounterShift { get; set; }

    public virtual Employee FromEmployee { get; set; } = null!;

    public virtual Shift Shift { get; set; } = null!;

    public virtual Employee ToEmployee { get; set; } = null!;
}
