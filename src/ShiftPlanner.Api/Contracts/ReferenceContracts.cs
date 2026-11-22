namespace ShiftPlanner.Api.Contracts;

public sealed record WorkZoneDto(int Id, string Name, string? Description);

public sealed record ShiftTypeDto(int Id, string Name, TimeOnly StartTime, int DurationHours);

public sealed record RoleDto(int Id, string Name);
