using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;
using ShiftPlanner.Lab2.Ado;

namespace ShiftPlanner.Lab2.Ef;

public sealed class EfShiftService(IDbContextFactory<ShiftPlannerDbContext> factory)
{
    public async Task<int> CreateAsync(ShiftInput input, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var duration = await GetDurationAsync(db, input.ShiftTypeId, ct);
        var shift = new Shift
        {
            WorkZoneId = input.WorkZoneId,
            ShiftTypeId = input.ShiftTypeId,
            StartsAt = input.StartsAt,
            EndsAt = input.StartsAt.AddHours(duration),
            RequiredEmployees = input.RequiredEmployees,
            Status = input.Status,
            UpdatedAt = DateTime.UtcNow
        };
        db.Shifts.Add(shift);
        await db.SaveChangesAsync(ct);
        return shift.Id;
    }

    public async Task<Shift?> GetAsync(int id, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Shifts
            .AsNoTracking()
            .Include(s => s.WorkZone)
            .Include(s => s.ShiftType)
            .Include(s => s.Assignments).ThenInclude(a => a.Employee)
            .SingleOrDefaultAsync(s => s.Id == id, ct);
    }

    public async Task<bool> UpdateAsync(int id, ShiftInput input, byte[] version, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var shift = await db.Shifts.FindAsync([id], ct);
        if (shift is null)
        {
            return false;
        }

        db.Entry(shift).Property(s => s.Version).OriginalValue = version;
        var duration = await GetDurationAsync(db, input.ShiftTypeId, ct);
        shift.WorkZoneId = input.WorkZoneId;
        shift.ShiftTypeId = input.ShiftTypeId;
        shift.StartsAt = input.StartsAt;
        shift.EndsAt = input.StartsAt.AddHours(duration);
        shift.RequiredEmployees = input.RequiredEmployees;
        shift.Status = input.Status;
        shift.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
            return true;
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new DataConflictException($"Зміну #{id} вже змінив інший користувач. Оновіть дані та повторіть спробу.", ex);
        }
    }

    public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var shift = await db.Shifts.FindAsync([id], ct);
        if (shift is null)
        {
            return DeleteResult.NotFound;
        }
        db.Shifts.Remove(shift);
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

    private static async Task<int> GetDurationAsync(ShiftPlannerDbContext db, int shiftTypeId, CancellationToken ct) =>
        await db.ShiftTypes.Where(t => t.Id == shiftTypeId).Select(t => (int?)t.DurationHours).SingleOrDefaultAsync(ct)
            ?? throw new BusinessRuleException($"Тип зміни #{shiftTypeId} не існує.");
}
