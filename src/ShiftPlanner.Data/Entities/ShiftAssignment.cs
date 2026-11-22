namespace ShiftPlanner.Data.Entities;

public sealed class ShiftAssignment
{
    public int ShiftId { get; set; }
    public Shift? Shift { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime AssignedAt { get; set; }
}
