using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Api.Contracts;
using ShiftPlanner.Api.Mapping;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Api.Services;

public interface IEmployeeService
{
    Task<PagedResponse<EmployeeDto>> GetAsync(EmployeeQuery query, CancellationToken ct);
    Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken ct);
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct);
    Task<bool> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken ct);
    Task<bool> DeleteAsync(int id, CancellationToken ct);
}

public sealed class EmployeeService(ShiftPlannerDbContext db, ShiftPlannerMapper mapper, ILogger<EmployeeService> logger) : IEmployeeService
{
    public async Task<PagedResponse<EmployeeDto>> GetAsync(EmployeeQuery q, CancellationToken ct)
    {
        var query = db.Employees.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q.Search))
        {
            query = query.Where(e => e.FullName.Contains(q.Search) || e.PersonnelNumber.Contains(q.Search));
        }
        if (q.RoleId is not null)
        {
            query = query.Where(e => e.RoleId == q.RoleId);
        }
        if (q.IsActive is not null)
        {
            query = query.Where(e => e.IsActive == q.IsActive);
        }

        query = (q.SortBy, q.Descending) switch
        {
            ("personnelNumber", false) => query.OrderBy(e => e.PersonnelNumber),
            ("personnelNumber", true) => query.OrderByDescending(e => e.PersonnelNumber),
            ("hourlyRate", false) => query.OrderBy(e => e.HourlyRate).ThenBy(e => e.Id),
            ("hourlyRate", true) => query.OrderByDescending(e => e.HourlyRate).ThenBy(e => e.Id),
            (_, true) => query.OrderByDescending(e => e.FullName).ThenBy(e => e.Id),
            _ => query.OrderBy(e => e.FullName).ThenBy(e => e.Id)
        };

        var total = await query.CountAsync(ct);
        var items = await mapper.ProjectToDto(query.Skip((q.Page - 1) * q.PageSize).Take(q.PageSize)).ToListAsync(ct);
        return new PagedResponse<EmployeeDto>(items, q.Page, q.PageSize, total);
    }

    public async Task<EmployeeDto?> GetByIdAsync(int id, CancellationToken ct) =>
        await db.Employees.AsNoTracking().Include(e => e.Role).SingleOrDefaultAsync(e => e.Id == id, ct) is { } employee
            ? mapper.ToDto(employee)
            : null;

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken ct)
    {
        await EnsureRoleExistsAsync(dto.RoleId, ct);
        await EnsureUniqueAsync(dto.PersonnelNumber, dto.Email, null, ct);

        var employee = mapper.ToEntity(dto);
        db.Employees.Add(employee);
        await SaveAsync(ct);
        logger.LogInformation("Створено працівника {PersonnelNumber} (Id={Id})", employee.PersonnelNumber, employee.Id);

        await db.Entry(employee).Reference(e => e.Role).LoadAsync(ct);
        return mapper.ToDto(employee);
    }

    public async Task<bool> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken ct)
    {
        var employee = await db.Employees.FindAsync([id], ct);
        if (employee is null)
        {
            return false;
        }

        await EnsureRoleExistsAsync(dto.RoleId, ct);
        await EnsureUniqueAsync(employee.PersonnelNumber, dto.Email, id, ct);
        mapper.Update(dto, employee);
        await SaveAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct)
    {
        var employee = await db.Employees.FindAsync([id], ct);
        if (employee is null)
        {
            return false;
        }

        if (await db.ShiftAssignments.AnyAsync(a => a.EmployeeId == id, ct))
        {
            throw new ConflictException("Працівник має призначення на зміни. Замість видалення деактивуйте його (IsActive = false).");
        }

        db.Employees.Remove(employee);
        await SaveAsync(ct);
        return true;
    }

    private async Task EnsureRoleExistsAsync(int roleId, CancellationToken ct)
    {
        if (!await db.Roles.AnyAsync(r => r.Id == roleId, ct))
        {
            throw new BusinessRuleException($"Роль з Id={roleId} не існує.");
        }
    }

    private async Task EnsureUniqueAsync(string personnelNumber, string email, int? exceptId, CancellationToken ct)
    {
        var exists = await db.Employees.AnyAsync(e => (e.PersonnelNumber == personnelNumber || e.Email == email) && e.Id != exceptId, ct);
        if (exists)
        {
            throw new ConflictException($"Працівник з табельним номером {personnelNumber} або email {email} вже існує.");
        }
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            throw new ConflictException("Табельний номер або email вже використовується.");
        }
    }
}
