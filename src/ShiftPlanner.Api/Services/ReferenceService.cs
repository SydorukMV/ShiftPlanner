using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Mapping;
using ShiftPlanner.Data;

namespace ShiftPlanner.Api.Services;

public interface IReferenceService
{
    Task<IReadOnlyList<WorkZoneDto>> GetWorkZonesAsync(CancellationToken ct);
    Task<IReadOnlyList<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct);
    Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct);
}

public sealed class ReferenceService(ShiftPlannerDbContext db, ShiftPlannerMapper mapper) : IReferenceService
{
    public async Task<IReadOnlyList<WorkZoneDto>> GetWorkZonesAsync(CancellationToken ct) =>
        (await db.WorkZones.AsNoTracking().OrderBy(z => z.Name).ToListAsync(ct)).Select(mapper.ToDto).ToList();

    public async Task<IReadOnlyList<ShiftTypeDto>> GetShiftTypesAsync(CancellationToken ct) =>
        (await db.ShiftTypes.AsNoTracking().OrderBy(t => t.StartTime).ToListAsync(ct)).Select(mapper.ToDto).ToList();

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct) =>
        (await db.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync(ct)).Select(mapper.ToDto).ToList();
}
