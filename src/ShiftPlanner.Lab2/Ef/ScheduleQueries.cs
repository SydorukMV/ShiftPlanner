using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Lab2.Ef;

public sealed class ScheduleQueries(IDbContextFactory<ShiftPlannerDbContext> factory)
{
    public static readonly DateTime WeekBase = new(2024, 1, 1);

    public static IQueryable<Shift> FilterShifts(ShiftPlannerDbContext db, int? zoneId, DateTime from, DateTime to, ShiftStatus? status)
    {
        var query = db.Shifts
            .AsNoTracking()
            .Include(s => s.WorkZone)
            .Include(s => s.ShiftType)
            .Where(s => s.StartsAt >= from && s.StartsAt < to);

        if (zoneId is not null)
        {
            query = query.Where(s => s.WorkZoneId == zoneId);
        }
        if (status is not null)
        {
            query = query.Where(s => s.Status == status);
        }
        return query.OrderBy(s => s.StartsAt);
    }

    public static IQueryable<OpenShiftDto> OpenShifts(ShiftPlannerDbContext db, DateTime from, DateTime to) =>
        db.Shifts
            .Where(s => s.StartsAt >= from && s.StartsAt < to && s.Status != ShiftStatus.Cancelled)
            .Where(s => s.Assignments.Count < s.RequiredEmployees)
            .OrderBy(s => s.StartsAt)
            .Select(s => new OpenShiftDto(s.Id, s.WorkZone!.Name, s.ShiftType!.Name, s.StartsAt, s.RequiredEmployees, s.Assignments.Count));

    public static IQueryable<WeeklyLoadDto> WeeklyLoad(ShiftPlannerDbContext db, DateTime from, DateTime to) =>
        db.Shifts
            .Where(s => s.StartsAt >= from && s.StartsAt < to)
            .SelectMany(s => s.Assignments, (s, a) => new { a.EmployeeId, a.Employee!.FullName, s.StartsAt, s.EndsAt })
            .GroupBy(x => new { x.EmployeeId, x.FullName, Week = EF.Functions.DateDiffDay(WeekBase, x.StartsAt) / 7 })
            .Select(g => new
            {
                g.Key.EmployeeId,
                g.Key.FullName,
                g.Key.Week,
                ShiftCount = g.Count(),
                TotalMinutes = g.Sum(x => EF.Functions.DateDiffMinute(x.StartsAt, x.EndsAt)),
                FirstShift = g.Min(x => x.StartsAt)
            })
            .OrderBy(x => x.Week)
            .ThenByDescending(x => x.TotalMinutes)
            .ThenBy(x => x.FullName)
            .Select(x => new WeeklyLoadDto(x.EmployeeId, x.FullName, x.Week, x.ShiftCount, x.TotalMinutes, x.FirstShift));

    public async Task<IReadOnlyList<Shift>> FindShiftsAsync(int? zoneId, DateTime from, DateTime to, ShiftStatus? status, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await FilterShifts(db, zoneId, from, to, status).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Employee>> GetEmployeesSortedAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Employees
            .AsNoTracking()
            .Include(e => e.Role)
            .OrderBy(e => e.Role!.Name)
            .ThenByDescending(e => e.HourlyRate)
            .ThenBy(e => e.FullName)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<OpenShiftDto>> GetOpenShiftsAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await OpenShifts(db, from, to).ToListAsync(ct);
    }

    public async Task<Employee?> GetEmployeeProfileAsync(int employeeId, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Employees
            .AsNoTracking()
            .Include(e => e.Role)
            .Include(e => e.Qualifications).ThenInclude(q => q.Qualification)
            .SingleOrDefaultAsync(e => e.Id == employeeId, ct);
    }

    public async Task<IReadOnlyList<WeeklyLoadDto>> GetWeeklyLoadAsync(DateTime from, DateTime to, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await WeeklyLoad(db, from, to).ToListAsync(ct);
    }

    public async Task<PagedResult<EmployeeListItemDto>> GetEmployeesPageAsync(int page, int pageSize, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var query = db.Employees.Where(e => e.IsActive);
        var total = await query.CountAsync(ct);
        var items = await query
            .OrderBy(e => e.FullName)
            .ThenBy(e => e.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(e => new EmployeeListItemDto(e.Id, e.PersonnelNumber, e.FullName, e.Role!.Name))
            .ToListAsync(ct);
        return new PagedResult<EmployeeListItemDto>(items, page, pageSize, total);
    }
}
