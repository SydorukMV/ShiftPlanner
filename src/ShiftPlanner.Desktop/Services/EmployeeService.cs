using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Desktop.Services;

public sealed class EmployeeService(IDbContextFactory<ShiftPlannerDbContext> factory) : IEmployeeService
{
    public async Task<IReadOnlyList<EmployeeDto>> GetEmployeesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Employees
            .AsNoTracking()
            .OrderBy(e => e.FullName)
            .Select(e => new EmployeeDto(e.Id, e.PersonnelNumber, e.FullName, e.Email, e.RoleId, e.Role!.Name, e.HourlyRate, e.MaxWeeklyHours, e.IsActive))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<RoleDto>> GetRolesAsync(CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Roles.AsNoTracking().OrderBy(r => r.Name).Select(r => new RoleDto(r.Id, r.Name)).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<UnavailabilityDto>> GetUnavailabilitiesAsync(int employeeId, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        return await db.Unavailabilities
            .AsNoTracking()
            .Where(u => u.EmployeeId == employeeId)
            .OrderBy(u => u.StartsAt)
            .Select(u => new UnavailabilityDto(u.Id, u.StartsAt, u.EndsAt, u.Reason))
            .ToListAsync(ct);
    }

    public async Task<EmployeeDto> CreateAsync(SaveEmployeeRequest request, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var employee = new Employee
        {
            PersonnelNumber = request.PersonnelNumber,
            FullName = request.FullName,
            Email = request.Email,
            RoleId = request.RoleId,
            HourlyRate = request.HourlyRate,
            MaxWeeklyHours = request.MaxWeeklyHours,
            IsActive = request.IsActive
        };
        db.Employees.Add(employee);
        await SaveAsync(db, ct);
        return await GetAsync(db, employee.Id, ct);
    }

    public async Task<EmployeeDto> UpdateAsync(int id, SaveEmployeeRequest request, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        var employee = await db.Employees.FindAsync([id], ct)
            ?? throw new ServiceException($"Працівника з Id={id} вже не існує.");
        employee.FullName = request.FullName;
        employee.Email = request.Email;
        employee.RoleId = request.RoleId;
        employee.HourlyRate = request.HourlyRate;
        employee.MaxWeeklyHours = request.MaxWeeklyHours;
        employee.IsActive = request.IsActive;
        await SaveAsync(db, ct);
        return await GetAsync(db, id, ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        if (await db.ShiftAssignments.AnyAsync(a => a.EmployeeId == id, ct))
        {
            throw new ServiceException("Працівник має призначення на зміни. Деактивуйте його замість видалення.");
        }
        await db.Employees.Where(e => e.Id == id).ExecuteDeleteAsync(ct);
    }

    public async Task DeleteUnavailabilityAsync(int id, CancellationToken ct = default)
    {
        await using var db = await factory.CreateDbContextAsync(ct);
        await db.Unavailabilities.Where(u => u.Id == id).ExecuteDeleteAsync(ct);
    }

    private static Task<EmployeeDto> GetAsync(ShiftPlannerDbContext db, int id, CancellationToken ct) =>
        db.Employees.AsNoTracking()
            .Where(e => e.Id == id)
            .Select(e => new EmployeeDto(e.Id, e.PersonnelNumber, e.FullName, e.Email, e.RoleId, e.Role!.Name, e.HourlyRate, e.MaxWeeklyHours, e.IsActive))
            .SingleAsync(ct);

    private static async Task SaveAsync(ShiftPlannerDbContext db, CancellationToken ct)
    {
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2627 or 2601 })
        {
            throw new ServiceException("Табельний номер або email уже використовується іншим працівником.", ex);
        }
    }
}
