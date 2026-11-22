using System.ComponentModel.DataAnnotations;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Contracts;

public sealed record ShiftDto(
    int Id, int WorkZoneId, string WorkZoneName, int ShiftTypeId, string ShiftTypeName,
    DateTime StartsAt, DateTime EndsAt, int RequiredEmployees, int AssignedEmployees, ShiftStatus Status);

public sealed record AssignedEmployeeDto(int EmployeeId, string PersonnelNumber, string FullName, DateTime AssignedAt);

public sealed record ShiftDetailsDto(
    int Id, int WorkZoneId, string WorkZoneName, int ShiftTypeId, string ShiftTypeName,
    DateTime StartsAt, DateTime EndsAt, int RequiredEmployees, ShiftStatus Status,
    IReadOnlyList<AssignedEmployeeDto> Assignments, string Version);

public sealed record CreateShiftDto(int WorkZoneId, int ShiftTypeId, DateTime StartsAt, int RequiredEmployees, ShiftStatus Status);

public sealed record UpdateShiftDto(int WorkZoneId, int ShiftTypeId, DateTime StartsAt, int RequiredEmployees, ShiftStatus Status, string Version);

public sealed record AssignEmployeeDto(
    [Range(1, int.MaxValue, ErrorMessage = "Працівник є обов'язковим.")]
    int EmployeeId);

public sealed record ScheduleItemDto(int ShiftId, string WorkZoneName, string ShiftTypeName, DateTime StartsAt, DateTime EndsAt, ShiftStatus Status);

public sealed class ShiftQuery : PageQuery
{
    public int? ZoneId { get; set; }

    public DateTime? From { get; set; }

    public DateTime? To { get; set; }

    public ShiftStatus? Status { get; set; }

    public bool OnlyUnderstaffed { get; set; }

    [RegularExpression("^(startsAt|zone|requiredEmployees)$", ErrorMessage = "Сортування можливе за startsAt, zone або requiredEmployees.")]
    public string SortBy { get; set; } = "startsAt";
}
