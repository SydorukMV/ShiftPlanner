using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class EmployeeQualification
{
    public int EmployeeId { get; set; }

    public int QualificationId { get; set; }

    public DateOnly ObtainedOn { get; set; }

    public virtual Employee Employee { get; set; } = null!;

    public virtual Qualification Qualification { get; set; } = null!;
}
