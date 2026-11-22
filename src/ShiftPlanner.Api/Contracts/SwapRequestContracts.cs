using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Contracts;

public sealed record SwapRequestDto(
    int Id, SwapRequestType Type, SwapRequestStatus Status, int ShiftId, DateTime ShiftStartsAt,
    int FromEmployeeId, string FromEmployeeName, int ToEmployeeId, string ToEmployeeName,
    int? CounterShiftId, string? Comment, DateTime CreatedAt, DateTime? DecidedAt);

public sealed record CreateSwapRequestDto(SwapRequestType Type, int ShiftId, int ToEmployeeId, int? CounterShiftId, string? Comment);

public sealed class SwapRequestQuery : PageQuery
{
    public SwapRequestStatus? Status { get; set; }
}
