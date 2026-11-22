using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;

namespace ShiftPlanner.Desktop.Services;

public sealed class ShiftService(IDbContextFactory<ShiftPlannerDbContext> factory) : IShiftService
{
    public async Task<IReadOnlyList<WorkZoneDto>> GetWorkZonesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WorkZones.AsNoTracking().OrderBy(z => z.Name).Select(z => new WorkZoneDto(z.Id, z.Name)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<ShiftDto>> GetShiftsAsync(DateTime weekStart, int? zoneId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var weekEnd = weekStart.AddDays(7);
        return await db.Shifts
            .AsNoTracking()
            .Where(s => s.StartsAt >= weekStart && s.StartsAt < weekEnd)
            .Where(s => zoneId == null || s.WorkZoneId == zoneId)
            .OrderBy(s => s.StartsAt)
            .ThenBy(s => s.WorkZone!.Name)
            .Select(s => new ShiftDto(s.Id, s.WorkZone!.Name, s.ShiftType!.Name, s.StartsAt, s.EndsAt,
                s.RequiredEmployees, s.Assignments.Count, s.Status.ToString()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<AssignmentDto>> GetAssignmentsAsync(int shiftId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.ShiftAssignments
            .AsNoTracking()
            .Where(a => a.ShiftId == shiftId)
            .OrderBy(a => a.Employee!.FullName)
            .Select(a => new AssignmentDto(a.EmployeeId, a.Employee!.PersonnelNumber, a.Employee.FullName, a.AssignedAt))
            .ToListAsync(ct);
    }

    public async Task RemoveAssignmentAsync(int shiftId, int employeeId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var removed = await db.ShiftAssignments.Where(a => a.ShiftId == shiftId && a.EmployeeId == employeeId).ExecuteDeleteAsync(ct);
        if (removed == 0)
        {
            throw new ServiceException("Призначення вже не існує. Оновіть список.");
        }
    }
}
