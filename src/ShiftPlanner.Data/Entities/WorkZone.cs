namespace ShiftPlanner.Data.Entities;

public sealed class WorkZone
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public string? Description { get; set; }
    public ICollection<Shift> Shifts { get; set; } = [];
}
