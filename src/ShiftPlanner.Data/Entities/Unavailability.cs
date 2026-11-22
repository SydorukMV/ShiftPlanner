namespace ShiftPlanner.Data.Entities;

public sealed class Unavailability
{
    public int Id { get; set; }
    public int EmployeeId { get; set; }
    public Employee? Employee { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public required string Reason { get; set; }
}
