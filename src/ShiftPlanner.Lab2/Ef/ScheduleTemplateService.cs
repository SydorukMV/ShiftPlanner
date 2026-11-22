using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;
using ShiftPlanner.Lab2.Ado;

namespace ShiftPlanner.Lab2.Ef;

public sealed class ScheduleTemplateService(IDbContextFactory<ShiftPlannerDbContext> factory, ILogger<ScheduleTemplateService> logger)
{
    public async Task<CopyWeekResult> CopyWeekAsync(DateTime sourceWeekStart, DateTime targetWeekStart, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var sourceEnd = sourceWeekStart.AddDays(7);
        var targetEnd = targetWeekStart.AddDays(7);
        var offset = targetWeekStart - sourceWeekStart;

        var template = await db.Shifts
            .AsNoTracking()
            .Include(s => s.Assignments)
            .Where(s => s.StartsAt >= sourceWeekStart && s.StartsAt < sourceEnd && s.Status != ShiftStatus.Cancelled)
            .OrderBy(s => s.StartsAt)
            .ToListAsync(ct);
        if (template.Count == 0)
        {
            throw new BusinessRuleException("Тиждень-шаблон не містить змін.");
        }

        var unavailable = await db.Unavailabilities
            .AsNoTracking()
            .Where(u => u.StartsAt < targetEnd && u.EndsAt > targetWeekStart)
            .ToListAsync(ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        try
        {
            var deletedDrafts = await db.Shifts
                .Where(s => s.StartsAt >= targetWeekStart && s.StartsAt < targetEnd
                    && s.Status == ShiftStatus.Draft && !s.Assignments.Any())
                .ExecuteDeleteAsync(ct);

            var occupied = await db.Shifts
                .Where(s => s.StartsAt >= targetWeekStart && s.StartsAt < targetEnd)
                .Select(s => new { s.WorkZoneId, s.StartsAt })
                .ToListAsync(ct);

            var createdAssignments = 0;
            var skipped = 0;
            foreach (var source in template)
            {
                var startsAt = source.StartsAt + offset;
                if (occupied.Any(o => o.WorkZoneId == source.WorkZoneId && o.StartsAt == startsAt))
                {
                    throw new BusinessRuleException($"У зоні #{source.WorkZoneId} вже є зміна на {startsAt:dd.MM HH:mm}.");
                }

                var shift = new Shift
                {
                    WorkZoneId = source.WorkZoneId,
                    ShiftTypeId = source.ShiftTypeId,
                    StartsAt = startsAt,
                    EndsAt = source.EndsAt + offset,
                    RequiredEmployees = source.RequiredEmployees,
                    Status = ShiftStatus.Draft,
                    UpdatedAt = DateTime.UtcNow
                };

                foreach (var assignment in source.Assignments)
                {
                    var isUnavailable = unavailable.Any(u => u.EmployeeId == assignment.EmployeeId
                        && u.StartsAt < shift.EndsAt && u.EndsAt > shift.StartsAt);
                    if (isUnavailable)
                    {
                        skipped++;
                        continue;
                    }
                    shift.Assignments.Add(new ShiftAssignment { EmployeeId = assignment.EmployeeId, AssignedAt = DateTime.UtcNow });
                    createdAssignments++;
                }

                db.Shifts.Add(shift);
            }

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
            return new CopyWeekResult(template.Count, createdAssignments, skipped, deletedDrafts);
        }
        catch
        {
            try
            {
                await transaction.RollbackAsync(CancellationToken.None);
            }
            catch (Exception rollbackError)
            {
                logger.LogWarning(rollbackError, "Rollback failed.");
            }
            throw;
        }
    }
}
