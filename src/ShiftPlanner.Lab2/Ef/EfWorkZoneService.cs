using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;
using ShiftPlanner.Lab2.Ado;

namespace ShiftPlanner.Lab2.Ef;

public sealed class EfWorkZoneService(IDbContextFactory<ShiftPlannerDbContext> factory)
{
    public async Task<int> CreateAsync(string name, string? description, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var zone = new WorkZone { Name = name, Description = description };
        db.WorkZones.Add(zone);
        await SaveAsync(db, name, ct);
        return zone.Id;
    }

    public async Task<IReadOnlyList<WorkZone>> GetAllAsync(CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.WorkZones.AsNoTracking().OrderBy(z => z.Name).ToListAsync(ct);
    }

    public async Task<bool> UpdateAsync(int id, string name, string? description, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var zone = await db.WorkZones.FindAsync([id], ct);
        if (zone is null)
        {
            return false;
        }
        zone.Name = name;
        zone.Description = description;
        await SaveAsync(db, name, ct);
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var zone = await db.WorkZones.FindAsync([id], ct);
        if (zone is null)
        {
            return DeleteResult.NotFound;
        }
        db.WorkZones.Remove(zone);
        try
        {
            await db.SaveChangesAsync(ct);
            return DeleteResult.Deleted;
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 547 })
        {
            return DeleteResult.HasDependencies;
        }
    }

    private static async Task SaveAsync(ShiftPlannerDbContext db, string name, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            throw new DataConflictException($"Робоча зона «{name}» вже існує.", ex);
        }
    }
}
