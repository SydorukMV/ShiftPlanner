namespace ShiftPlanner.Data.Entities;

public sealed class SwapRequest
{
    public int Id { get; set; }
    public SwapRequestType Type { get; set; }
    public int ShiftId { get; set; }
    public Shift? Shift { get; set; }
    public int FromEmployeeId { get; set; }
    public Employee? FromEmployee { get; set; }
    public int ToEmployeeId { get; set; }
    public Employee? ToEmployee { get; set; }
    public int? CounterShiftId { get; set; }
    public Shift? CounterShift { get; set; }
    public SwapRequestStatus Status { get; set; } = SwapRequestStatus.Pending;
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? DecidedAt { get; set; }
}
