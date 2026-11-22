using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Authorization;
using ShiftPlanner.Data;

namespace ShiftPlanner.Api.Services;

public interface ICurrentUser
{
    string? Email { get; }
    bool CanManageSchedule { get; }
    Task<int> GetEmployeeIdAsync(CancellationToken ct);
}

public sealed class CurrentUser(IHttpContextAccessor accessor, ShiftPlannerDbContext db) : ICurrentUser
{
    private int? _employeeId;

    public string? Email => accessor.HttpContext?.User.FindFirst("email")?.Value;

    public bool CanManageSchedule =>
        accessor.HttpContext?.User is { } user && (user.IsInRole(AppRoles.Manager) || user.IsInRole(AppRoles.Admin));

    public async Task<int> GetEmployeeIdAsync(CancellationToken ct)
    {
        if (_employeeId is int cached)
        {
            return cached;
        }

        var email = Email ?? throw new ForbiddenAccessException("Токен не містить email користувача.");
        _employeeId = await db.Employees
            .Where(e => e.Email == email && e.IsActive)
            .Select(e => (int?)e.Id)
            .SingleOrDefaultAsync(ct)
            ?? throw new ForbiddenAccessException("Обліковий запис не пов'язаний з активним працівником.");
        return _employeeId.Value;
    }
}
