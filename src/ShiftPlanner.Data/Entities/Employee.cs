namespace ShiftPlanner.Data.Entities;

public sealed class Employee
{
    public int Id { get; set; }
    public required string PersonnelNumber { get; set; }
    public required string FullName { get; set; }
    public required string Email { get; set; }
    public int RoleId { get; set; }
    public Role? Role { get; set; }
    public decimal HourlyRate { get; set; }
    public int MaxWeeklyHours { get; set; }
    public bool IsActive { get; set; } = true;
    public ICollection<EmployeeQualification> Qualifications { get; set; } = [];
    public ICollection<ShiftAssignment> Assignments { get; set; } = [];
    public ICollection<Unavailability> Unavailabilities { get; set; } = [];
}
