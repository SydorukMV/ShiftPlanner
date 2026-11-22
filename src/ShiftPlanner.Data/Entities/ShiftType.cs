namespace ShiftPlanner.Data.Entities;

public sealed class ShiftType
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public TimeOnly StartTime { get; set; }
    public int DurationHours { get; set; }
    public ICollection<Shift> Shifts { get; set; } = [];
}
