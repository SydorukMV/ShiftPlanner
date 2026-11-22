using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Lab2.Ef;

public sealed record ShiftInput(int WorkZoneId, int ShiftTypeId, DateTime StartsAt, int RequiredEmployees, ShiftStatus Status);

public sealed record SwapRequestInput(SwapRequestType Type, int ShiftId, int FromEmployeeId, int ToEmployeeId, int? CounterShiftId, string? Comment);

public sealed record OpenShiftDto(int ShiftId, string Zone, string ShiftType, DateTime StartsAt, int Required, int Assigned)
{
    public int Missing => Required - Assigned;
}

public sealed record WeeklyLoadDto(int EmployeeId, string FullName, int WeekIndex, int ShiftCount, int TotalMinutes, DateTime FirstShift);

public sealed record EmployeeListItemDto(int Id, string PersonnelNumber, string FullName, string Role);

public sealed record PagedResult<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
}

public sealed record CopyWeekResult(int CreatedShifts, int CreatedAssignments, int SkippedAssignments, int DeletedDrafts);
