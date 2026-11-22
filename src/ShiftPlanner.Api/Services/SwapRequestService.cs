using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Mapping;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Services;

public interface ISwapRequestService
{
    Task<PagedResponse<SwapRequestDto>> GetAsync(SwapRequestQuery query, int? participantId, CancellationToken ct);
    Task<SwapRequestDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<SwapRequestDto> CreateAsync(int fromEmployeeId, CreateSwapRequestDto dto, CancellationToken ct);
    Task<SwapRequestDto> ApproveAsync(int id, CancellationToken ct);
}

public sealed class SwapRequestService(ShiftPlannerDbContext db, ShiftPlannerMapper mapper, IScheduleRules rules, TimeProvider clock) : ISwapRequestService
{
    public async Task<PagedResponse<SwapRequestDto>> GetAsync(SwapRequestQuery q, int? participantId, CancellationToken ct)
    {
        var query = db.SwapRequests.AsNoTracking();
        if (participantId is not null)
        {
            query = query.Where(r => r.FromEmployeeId == participantId || r.ToEmployeeId == participantId);
        }
        if (q.Status is not null)
        {
            query = query.Where(r => r.Status == q.Status);
        }

        query = q.Descending ? query.OrderByDescending(r => r.CreatedAt) : query.OrderBy(r => r.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await mapper.ProjectToDto(query.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)).ToListAsync(ct);
        return new PagedResponse<SwapRequestDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<SwapRequestDto?> GetByIdAsync(int id, CancellationToken ct) =>
        await mapper.ProjectToDto(db.SwapRequests.AsNoTracking().Where(r => r.Id == id)).SingleOrDefaultAsync(ct);

    public async Task<SwapRequestDto> CreateAsync(int fromEmployeeId, CreateSwapRequestDto dto, CancellationToken ct)
    {
        if (dto.ToEmployeeId == fromEmployeeId)
        {
            throw new BusinessRuleException("Неможливо передати зміну самому собі.");
        }
        if (!await db.ShiftAssignments.AnyAsync(a => a.ShiftId == dto.ShiftId && a.EmployeeId == fromEmployeeId, ct))
        {
            throw new BusinessRuleException($"Ви не призначені на зміну Id={dto.ShiftId}.");
        }
        if (!await db.Employees.AnyAsync(e => e.Id == dto.ToEmployeeId && e.IsActive, ct))
        {
            throw new BusinessRuleException($"Активного працівника з Id={dto.ToEmployeeId} не існує.");
        }
        if (dto.CounterShiftId is int counterId
            && !await db.ShiftAssignments.AnyAsync(a => a.ShiftId == counterId && a.EmployeeId == dto.ToEmployeeId, ct))
        {
            throw new BusinessRuleException($"Працівник Id={dto.ToEmployeeId} не призначений на зустрічну зміну Id={counterId}.");
        }
        if (await db.SwapRequests.AnyAsync(r => r.ShiftId == dto.ShiftId && r.FromEmployeeId == fromEmployeeId && r.Status == SwapRequestStatus.Pending, ct))
        {
            throw new ConflictException("Для цієї зміни вже є запит, що очікує розгляду.");
        }

        var request = new SwapRequest
        {
            Type = dto.Type,
            ShiftId = dto.ShiftId,
            FromEmployeeId = fromEmployeeId,
            ToEmployeeId = dto.ToEmployeeId,
            CounterShiftId = dto.CounterShiftId,
            Comment = dto.Comment,
            CreatedAt = clock.GetUtcNow().UtcDateTime
        };
        db.SwapRequests.Add(request);
        await db.SaveChangesAsync(ct);
        return (await GetByIdAsync(request.Id, ct))!;
    }

    public async Task<SwapRequestDto> ApproveAsync(int id, CancellationToken ct)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(ct);

        var request = await db.SwapRequests
            .Include(r => r.Shift).ThenInclude(s => s!.Assignments)
            .Include(r => r.CounterShift).ThenInclude(s => s!.Assignments)
            .SingleOrDefaultAsync(r => r.Id == id, ct)
            ?? throw new NotFoundException($"Запит з Id={id} відсутній.");

        if (request.Status != SwapRequestStatus.Pending)
        {
            throw new ConflictException($"Запит Id={id} вже розглянуто (статус {request.Status}).");
        }

        var released = request.CounterShiftId is int counter ? new[] { counter } : [];
        await rules.EnsureCanWorkAsync(request.ToEmployeeId, request.Shift!, released, ct);
        Reassign(request.Shift!, request.FromEmployeeId, request.ToEmployeeId);

        if (request.CounterShift is { } counterShift)
        {
            await rules.EnsureCanWorkAsync(request.FromEmployeeId, counterShift, [request.ShiftId], ct);
            Reassign(counterShift, request.ToEmployeeId, request.FromEmployeeId);
        }

        request.Status = SwapRequestStatus.Approved;
        request.DecidedAt = clock.GetUtcNow().UtcDateTime;
        await db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        return (await GetByIdAsync(id, ct))!;
    }

    private void Reassign(Shift shift, int fromEmployeeId, int toEmployeeId)
    {
        var current = shift.Assignments.SingleOrDefault(a => a.EmployeeId == fromEmployeeId)
            ?? throw new BusinessRuleException($"Працівник Id={fromEmployeeId} більше не призначений на зміну Id={shift.Id}.");
        if (shift.Assignments.Any(a => a.EmployeeId == toEmployeeId))
        {
            throw new ConflictException($"Працівник Id={toEmployeeId} уже призначений на зміну Id={shift.Id}.");
        }

        shift.Assignments.Remove(current);
        shift.Assignments.Add(new ShiftAssignment { EmployeeId = toEmployeeId, AssignedAt = clock.GetUtcNow().UtcDateTime });
        shift.UpdatedAt = clock.GetUtcNow().UtcDateTime;
    }
}
