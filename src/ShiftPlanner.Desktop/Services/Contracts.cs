namespace ShiftPlanner.Desktop.Services;

public sealed record RoleDto(int Id, string Name);

public sealed record EmployeeDto(
    int Id, string PersonnelNumber, string FullName, string Email,
    int RoleId, string RoleName, decimal HourlyRate, int MaxWeeklyHours, bool IsActive);

public sealed record SaveEmployeeRequest(
    string PersonnelNumber, string FullName, string Email,
    int RoleId, decimal HourlyRate, int MaxWeeklyHours, bool IsActive);

public sealed record UnavailabilityDto(int Id, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed record WorkZoneDto(int Id, string Name);

public sealed record ShiftDto(
    int Id, string WorkZoneName, string ShiftTypeName, DateTime StartsAt, DateTime EndsAt,
    int RequiredEmployees, int AssignedEmployees, string Status);

public sealed record AssignmentDto(int EmployeeId, string PersonnelNumber, string FullName, DateTime AssignedAt);

public sealed class ServiceException(string message, Exception? inner = null) : Exception(message, inner);
