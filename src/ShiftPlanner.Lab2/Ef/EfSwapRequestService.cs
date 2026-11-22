using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;
using ShiftPlanner.Lab2.Ado;

namespace ShiftPlanner.Lab2.Ef;

public sealed class EfSwapRequestService(IDbContextFactory<ShiftPlannerDbContext> factory)
{
    public async Task<int> CreateAsync(SwapRequestInput input, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var assigned = await db.ShiftAssignments.AnyAsync(a => a.ShiftId == input.ShiftId && a.EmployeeId == input.FromEmployeeId, ct);
        if (!assigned)
        {
            throw new BusinessRuleException($"Працівник #{input.FromEmployeeId} не призначений на зміну #{input.ShiftId}.");
        }
        if (input.Type == SwapRequestType.Swap && input.CounterShiftId is null)
        {
            throw new BusinessRuleException("Для обміну потрібно вказати зустрічну зміну.");
        }

        var request = new SwapRequest
        {
            Type = input.Type,
            ShiftId = input.ShiftId,
            FromEmployeeId = input.FromEmployeeId,
            ToEmployeeId = input.ToEmployeeId,
            CounterShiftId = input.CounterShiftId,
            Comment = input.Comment,
            CreatedAt = DateTime.UtcNow
        };
        db.SwapRequests.Add(request);
        await db.SaveChangesAsync(ct);
        return request.Id;
    }

    public async Task<IReadOnlyList<SwapRequest>> GetByStatusAsync(SwapRequestStatus status, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.SwapRequests
            .AsNoTracking()
            .Include(r => r.FromEmployee)
            .Include(r => r.ToEmployee)
            .Where(r => r.Status == status)
            .OrderBy(r => r.CreatedAt)
            .ToListAsync(ct);
    }

    public async Task<bool> UpdateCommentAsync(int id, string? comment, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var request = await db.SwapRequests.FindAsync([id], ct);
        if (request is null)
        {
            return false;
        }
        request.Comment = comment;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<DeleteResult> DeleteAsync(int id, CancellationToken ct)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var request = await db.SwapRequests.FindAsync([id], ct);
        if (request is null)
        {
            return DeleteResult.NotFound;
        }
        if (request.Status != SwapRequestStatus.Pending)
        {
            throw new BusinessRuleException($"Запит #{id} вже розглянуто, його не можна видалити.");
        }
        db.SwapRequests.Remove(request);
        await db.SaveChangesAsync(ct);
        return DeleteResult.Deleted;
    }
}
