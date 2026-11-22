namespace ShiftPlanner.Data.Entities;

public sealed class Role
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public ICollection<Employee> Employees { get; set; } = [];
}
