namespace ShiftPlanner.Data.Entities;

public sealed class Shift
{
    public int Id { get; set; }
    public int WorkZoneId { get; set; }
    public WorkZone? WorkZone { get; set; }
    public int ShiftTypeId { get; set; }
    public ShiftType? ShiftType { get; set; }
    public DateTime StartsAt { get; set; }
    public DateTime EndsAt { get; set; }
    public int RequiredEmployees { get; set; }
    public ShiftStatus Status { get; set; } = ShiftStatus.Draft;
    public DateTime UpdatedAt { get; set; }
    public byte[] Version { get; set; } = [];
    public ICollection<ShiftAssignment> Assignments { get; set; } = [];
}
