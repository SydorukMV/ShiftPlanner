namespace ShiftPlanner.Data.Entities;

public sealed class Qualification
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public ICollection<EmployeeQualification> Employees { get; set; } = [];
}
