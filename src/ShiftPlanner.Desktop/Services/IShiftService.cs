namespace ShiftPlanner.Desktop.Services;

public interface IShiftService
{
    Task<IReadOnlyList<WorkZoneDto>> GetWorkZonesAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ShiftDto>> GetShiftsAsync(DateTime weekStart, int? zoneId, CancellationToken ct = default);
    Task<IReadOnlyList<AssignmentDto>> GetAssignmentsAsync(int shiftId, CancellationToken ct = default);
    Task RemoveAssignmentAsync(int shiftId, int employeeId, CancellationToken ct = default);
}
