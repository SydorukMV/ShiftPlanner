using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Services;

public interface IShiftService
{
    Task<PagedResponse<ShiftDto>> GetAsync(ShiftQuery query, CancellationToken ct);
    Task<ShiftDetailsDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<ShiftDetailsDto> CreateAsync(CreateShiftDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateShiftDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
    Task<AssignedEmployeeDto> AssignAsync(int shiftId, int employeeId, CancellationToken ct);
    Task<bool> UnassignAsync(int shiftId, int employeeId, CancellationToken ct);
    Task<IReadOnlyList<ScheduleItemDto>> GetScheduleAsync(int employeeId, DateTime from, DateTime to, CancellationToken ct);
}

public sealed class ShiftService(ShiftPlannerDbContext db, IScheduleRules rules, TimeProvider clock) : IShiftService
{
    public async Task<PagedResponse<ShiftDto>> GetAsync(ShiftQuery q, CancellationToken ct)
    {
        var query = db.Shifts.AsNoTracking();

        if (q.ZoneId is not null)
        {
            query = query.Where(s => s.WorkZoneId == q.ZoneId);
        }
        if (q.From is not null)
        {
            query = query.Where(s => s.StartsAt >= q.From);
        }
        if (q.To is not null)
        {
            query = query.Where(s => s.StartsAt < q.To);
        }
        if (q.Status is not null)
        {
            query = query.Where(s => s.Status == q.Status);
        }
        if (q.OnlyUnderstaffed)
        {
            query = query.Where(s => s.Assignments.Count < s.RequiredEmployees);
        }

        query = (q.SortBy, q.Descending) switch
        {
            ("zone", false) => query.OrderBy(s => s.WorkZone!.Name).ThenBy(s => s.StartsAt),
            ("zone", true) => query.OrderByDescending(s => s.WorkZone!.Name).ThenBy(s => s.StartsAt),
            ("requiredEmployees", false) => query.OrderBy(s => s.RequiredEmployees).ThenBy(s => s.StartsAt),
            ("requiredEmployees", true) => query.OrderByDescending(s => s.RequiredEmployees).ThenBy(s => s.StartsAt),
            (_, true) => query.OrderByDescending(s => s.StartsAt).ThenBy(s => s.Id),
            _ => query.OrderBy(s => s.StartsAt).ThenBy(s => s.Id)
        };

        var total = await query.CountAsync(ct);
        var items = await query
            .Skip((q.Page - 1) * q.PageSize)
            .Take(q.PageSize)
            .Select(s => new ShiftDto(
                s.Id, s.WorkZoneId, s.WorkZone!.Name, s.ShiftTypeId, s.ShiftType!.Name,
                s.StartsAt, s.EndsAt, s.RequiredEmployees, s.Assignments.Count, s.Status))
            .ToListAsync(ct);
        return new PagedResponse<ShiftDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<ShiftDetailsDto?> GetByIdAsync(int id, CancellationToken ct)
    {
        var shift = await db.Shifts
            .AsNoTracking()
            .Include(s => s.WorkZone)
            .Include(s => s.ShiftType)
            .Include(s => s.Assignments).ThenInclude(a => a.Employee)
            .SingleOrDefaultAsync(s => s.Id == id, ct);
        return shift is null ? null : ToDetails(shift);
    }

    public async Task<ShiftDetailsDto> CreateAsync(CreateShiftDto dto, CancellationToken ct)
    {
        var duration = await GetDurationAsync(dto.WorkZoneId, dto.ShiftTypeId, ct);
        await EnsureSlotIsFreeAsync(dto.WorkZoneId, dto.StartsAt, null, ct);

        var shift = new Shift
        {
            WorkZoneId = dto.WorkZoneId,
            ShiftTypeId = dto.ShiftTypeId,
            StartsAt = dto.StartsAt,
            EndsAt = dto.StartsAt.AddHours(duration),
            RequiredEmployees = dto.RequiredEmployees,
            Status = dto.Status,
            UpdatedAt = clock.GetUtcNow().UtcDateTime
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync(ct);
        return (await GetByIdAsync(shift.Id, ct))!;
    }

    public async Task<bool> UpdateAsync(int id, UpdateShiftDto dto, CancellationToken ct)
    {
        var shift = await db.Shifts.Include(s => s.Assignments).SingleOrDefaultAsync(s => s.Id == id, ct);
        if (shift is null)
        {
            return false;
        }

        var duration = await GetDurationAsync(dto.WorkZoneId, dto.ShiftTypeId, ct);
        await EnsureSlotIsFreeAsync(dto.WorkZoneId, dto.StartsAt, id, ct);
        if (dto.RequiredEmployees < shift.Assignments.Count)
        {
            throw new BusinessRuleException($"На зміну вже призначено {shift.Assignments.Count} працівників, потрібна кількість не може бути меншою.");
        }

        db.Entry(shift).Property(s => s.Version).OriginalValue = Convert.FromBase64String(dto.Version);
        shift.WorkZoneId = dto.WorkZoneId;
        shift.ShiftTypeId = dto.ShiftTypeId;
        shift.StartsAt = dto.StartsAt;
        shift.EndsAt = dto.StartsAt.AddHours(duration);
        shift.RequiredEmployees = dto.RequiredEmployees;
        shift.Status = dto.Status;
        shift.UpdatedAt = clock.GetUtcNow().UtcDateTime;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ConflictException($"Зміну Id={id} вже змінив інший користувач. Завантажте актуальну версію та повторіть спробу.");
        }
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        if (await db.SwapRequests.AnyAsync(r => r.CounterShiftId == id, ct))
        {
            throw new ConflictException("Зміна використовується як зустрічна в запиті на обмін.");
        }
        return await db.Shifts.Where(s => s.Id == id).ExecuteDeleteAsync(ct) > 0;
    }

    public async Task<AssignedEmployeeDto> AssignAsync(int shiftId, int employeeId, CancellationToken ct)
    {
        var shift = await db.Shifts.Include(s => s.Assignments).SingleOrDefaultAsync(s => s.Id == shiftId, ct)
            ?? throw new NotFoundException($"Зміна з Id={shiftId} відсутня.");

        if (shift.Assignments.Any(a => a.EmployeeId == employeeId))
        {
            throw new ConflictException("Працівник уже призначений на цю зміну.");
        }
        if (shift.Status == ShiftStatus.Cancelled)
        {
            throw new BusinessRuleException("Неможливо призначити працівника на скасовану зміну.");
        }
        if (shift.Assignments.Count >= shift.RequiredEmployees)
        {
            throw new BusinessRuleException($"Зміна вже укомплектована ({shift.RequiredEmployees} з {shift.RequiredEmployees}).");
        }

        await rules.EnsureCanWorkAsync(employeeId, shift, [], ct);

        var assignment = new ShiftAssignment { EmployeeId = employeeId, AssignedAt = clock.GetUtcNow().UtcDateTime };
        shift.Assignments.Add(assignment);
        shift.UpdatedAt = assignment.AssignedAt;
        await db.SaveChangesAsync(ct);

        var employee = await db.Employees.AsNoTracking().SingleAsync(e => e.Id == employeeId, ct);
        return new AssignedEmployeeDto(employee.Id, employee.PersonnelNumber, employee.FullName, assignment.AssignedAt);
    }

    public async Task<bool> UnassignAsync(int shiftId, int employeeId, CancellationToken ct) =>
        await db.ShiftAssignments.Where(a => a.ShiftId == shiftId && a.EmployeeId == employeeId).ExecuteDeleteAsync(ct) > 0;

    public async Task<IReadOnlyList<ScheduleItemDto>> GetScheduleAsync(int employeeId, DateTime from, DateTime to, CancellationToken ct) =>
        await db.ShiftAssignments
            .AsNoTracking()
            .Where(a => a.EmployeeId == employeeId && a.Shift!.StartsAt >= from && a.Shift.StartsAt < to)
            .OrderBy(a => a.Shift!.StartsAt)
            .Select(a => new ScheduleItemDto(a.ShiftId, a.Shift!.WorkZone!.Name, a.Shift.ShiftType!.Name, a.Shift.StartsAt, a.Shift.EndsAt, a.Shift.Status))
            .ToListAsync(ct);

    private async Task<int> GetDurationAsync(int zoneId, int shiftTypeId, CancellationToken ct)
    {
        if (!await db.WorkZones.AnyAsync(z => z.Id == zoneId, ct))
        {
            throw new BusinessRuleException($"Робоча зона з Id={zoneId} не існує.");
        }
        return await db.ShiftTypes.Where(t => t.Id == shiftTypeId).Select(t => (int?)t.DurationHours).SingleOrDefaultAsync(ct)
            ?? throw new BusinessRuleException($"Тип зміни з Id={shiftTypeId} не існує.");
    }

    private async Task EnsureSlotIsFreeAsync(int zoneId, DateTime startsAt, int? exceptId, CancellationToken ct)
    {
        if (await db.Shifts.AnyAsync(s => s.WorkZoneId == zoneId && s.StartsAt == startsAt && s.Id != exceptId, ct))
        {
            throw new ConflictException($"У цій зоні вже є зміна, що починається {startsAt:dd.MM.yyyy HH:mm}.");
        }
    }

    private static ShiftDetailsDto ToDetails(Shift s) => new(
        s.Id, s.WorkZoneId, s.WorkZone!.Name, s.ShiftTypeId, s.ShiftType!.Name, s.StartsAt, s.EndsAt,
        s.RequiredEmployees, s.Status,
        s.Assignments.OrderBy(a => a.Employee!.FullName)
            .Select(a => new AssignedEmployeeDto(a.EmployeeId, a.Employee!.PersonnelNumber, a.Employee.FullName, a.AssignedAt))
            .ToList(),
        Convert.ToBase64String(s.Version));
}
