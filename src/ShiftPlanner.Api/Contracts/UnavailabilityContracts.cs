namespace ShiftPlanner.Api.Contracts;

public sealed record UnavailabilityDto(int Id, int EmployeeId, string EmployeeName, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed record CreateUnavailabilityDto(int? EmployeeId, DateTime StartsAt, DateTime EndsAt, string Reason);

public sealed class UnavailabilityQuery : PageQuery
{
    public int? EmployeeId { get; set; }

    public DateTime? From { get; set; }
}
