using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Services;

public interface IScheduleRules
{
    Task EnsureCanWorkAsync(int employeeId, Shift shift, IReadOnlyCollection<int> releasedShiftIds, CancellationToken ct);
}

public sealed class ScheduleRules(ShiftPlannerDbContext db) : IScheduleRules
{
    public async Task EnsureCanWorkAsync(int employeeId, Shift shift, IReadOnlyCollection<int> releasedShiftIds, CancellationToken ct)
    {
        var employee = await db.Employees.AsNoTracking()
            .Where(e => e.Id == employeeId)
            .Select(e => new { e.FullName, e.IsActive, e.MaxWeeklyHours })
            .SingleOrDefaultAsync(ct)
            ?? throw new BusinessRuleException($"Працівника з Id={employeeId} не існує.");

        if (!employee.IsActive)
        {
            throw new BusinessRuleException($"{employee.FullName} деактивований і не може працювати на змінах.");
        }

        var unavailable = await db.Unavailabilities.AnyAsync(u => u.EmployeeId == employeeId
            && u.StartsAt < shift.EndsAt && u.EndsAt > shift.StartsAt, ct);
        if (unavailable)
        {
            throw new BusinessRuleException($"{employee.FullName} позначив цей час як недоступний.");
        }

        var otherShifts = db.ShiftAssignments
            .Where(a => a.EmployeeId == employeeId && a.ShiftId != shift.Id && !releasedShiftIds.Contains(a.ShiftId))
            .Select(a => a.Shift!)
            .Where(s => s.Status != ShiftStatus.Cancelled);

        var restStart = shift.StartsAt.AddHours(-SchedulingRules.MinRestHours);
        var restEnd = shift.EndsAt.AddHours(SchedulingRules.MinRestHours);
        if (await otherShifts.AnyAsync(s => s.StartsAt < restEnd && s.EndsAt > restStart, ct))
        {
            throw new BusinessRuleException($"{employee.FullName}: перетин змін або відпочинок між змінами менше {SchedulingRules.MinRestHours} год.");
        }

        var weekStart = SchedulingRules.WeekStart(shift.StartsAt);
        var weekEnd = weekStart.AddDays(7);
        var weekMinutes = await otherShifts
            .Where(s => s.StartsAt >= weekStart && s.StartsAt < weekEnd)
            .SumAsync(s => EF.Functions.DateDiffMinute(s.StartsAt, s.EndsAt), ct);
        var totalHours = (weekMinutes + (shift.EndsAt - shift.StartsAt).TotalMinutes) / 60;
        if (totalHours > employee.MaxWeeklyHours)
        {
            throw new BusinessRuleException($"{employee.FullName}: {totalHours:0.#} год за тиждень перевищують ліміт {employee.MaxWeeklyHours} год.");
        }
    }
}
