using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Mapping;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Services;

public interface IUnavailabilityService
{
    Task<PagedResponse<UnavailabilityDto>> GetAsync(UnavailabilityQuery query, CancellationToken ct);
    Task<UnavailabilityDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<UnavailabilityDto> CreateAsync(int employeeId, CreateUnavailabilityDto dto, CancellationToken ct);
    Task<string?> GetOwnerEmailAsync(int id, CancellationToken ct);
    Task<string?> GetEmployeeEmailAsync(int employeeId, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public sealed class UnavailabilityService(ShiftPlannerDbContext db, ShiftPlannerMapper mapper) : IUnavailabilityService
{
    public async Task<PagedResponse<UnavailabilityDto>> GetAsync(UnavailabilityQuery q, CancellationToken ct)
    {
        var query = db.Unavailabilities.AsNoTracking();
        if (q.EmployeeId is not null)
        {
            query = query.Where(u => u.EmployeeId == q.EmployeeId);
        }
        if (q.From is not null)
        {
            query = query.Where(u => u.EndsAt > q.From);
        }

        query = q.Descending ? query.OrderByDescending(u => u.StartsAt) : query.OrderBy(u => u.StartsAt);
        var total = await query.CountAsync(ct);
        var items = await mapper.ProjectToDto(query.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)).ToListAsync(ct);
        return new PagedResponse<UnavailabilityDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<UnavailabilityDto?> GetByIdAsync(int id, CancellationToken ct) =>
        await mapper.ProjectToDto(db.Unavailabilities.AsNoTracking().Where(u => u.Id == id)).SingleOrDefaultAsync(ct);

    public async Task<UnavailabilityDto> CreateAsync(int employeeId, CreateUnavailabilityDto dto, CancellationToken ct)
    {
        if (!await db.Employees.AnyAsync(e => e.Id == employeeId, ct))
        {
            throw new BusinessRuleException($"Працівника з Id={employeeId} не існує.");
        }

        var overlaps = await db.Unavailabilities.AnyAsync(u => u.EmployeeId == employeeId && u.StartsAt < dto.EndsAt && u.EndsAt > dto.StartsAt, ct);
        if (overlaps)
        {
            throw new ConflictException("Період перетинається з уже заявленою недоступністю.");
        }

        var entity = new Unavailability { EmployeeId = employeeId, StartsAt = dto.StartsAt, EndsAt = dto.EndsAt, Reason = dto.Reason };
        db.Unavailabilities.Add(entity);
        await db.SaveChangesAsync(ct);
        return (await GetByIdAsync(entity.Id, ct))!;
    }

    public Task<string?> GetOwnerEmailAsync(int id, CancellationToken ct) =>
        db.Unavailabilities.Where(u => u.Id == id).Select(u => u.Employee!.Email).SingleOrDefaultAsync(ct);

    public Task<string?> GetEmployeeEmailAsync(int employeeId, CancellationToken ct) =>
        db.Employees.Where(e => e.Id == employeeId).Select(e => e.Email).SingleOrDefaultAsync(ct);

    public async Task<bool> DeleteAsync(int id, CancellationToken ct) =>
        await db.Unavailabilities.Where(u => u.Id == id).ExecuteDeleteAsync(ct) > 0;
}
