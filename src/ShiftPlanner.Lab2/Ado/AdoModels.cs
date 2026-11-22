namespace ShiftPlanner.Lab2.Ado;

public sealed record EmployeeRecord(
    int Id, string PersonnelNumber, string FullName, string Email,
    int RoleId, string RoleName, decimal HourlyRate, int MaxWeeklyHours, bool IsActive);

public sealed record EmployeeInput(
    string PersonnelNumber, string FullName, string Email,
    int RoleId, decimal HourlyRate, int MaxWeeklyHours);

public sealed record UnavailabilityRecord(int Id, int EmployeeId, string EmployeeName, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed record UnavailabilityInput(int EmployeeId, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed record ScheduleRow(
    int ShiftId, DateTime StartsAt, DateTime EndsAt, string ZoneName,
    string ShiftTypeName, string PersonnelNumber, string EmployeeName, string RoleName);

public sealed record WorkloadRow(
    int EmployeeId, string PersonnelNumber, string FullName, int MaxWeeklyHours,
    int ShiftCount, decimal TotalHours, DateTime? FirstShiftStart, DateTime? LastShiftEnd);

public enum DeleteResult
{
    Deleted,
    NotFound,
    HasDependencies
}

public sealed class DataConflictException(string message, Exception? inner = null) : Exception(message, inner);

public sealed class BusinessRuleException(string message) : Exception(message);
