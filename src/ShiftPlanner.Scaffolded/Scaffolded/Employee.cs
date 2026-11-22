using System;
using System.Collections.Generic;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class Employee
{
    public int Id { get; set; }

    public string PersonnelNumber { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string Email { get; set; } = null!;

    public int RoleId { get; set; }

    public decimal HourlyRate { get; set; }

    public int MaxWeeklyHours { get; set; }

    public bool IsActive { get; set; }

    public virtual ICollection<EmployeeQualification> EmployeeQualifications { get; set; } = new List<EmployeeQualification>();

    public virtual Role Role { get; set; } = null!;

    public virtual ICollection<ShiftAssignment> ShiftAssignments { get; set; } = new List<ShiftAssignment>();

    public virtual ICollection<SwapRequest> SwapRequestFromEmployees { get; set; } = new List<SwapRequest>();

    public virtual ICollection<SwapRequest> SwapRequestToEmployees { get; set; } = new List<SwapRequest>();

    public virtual ICollection<Unavailability> Unavailabilities { get; set; } = new List<Unavailability>();
}
