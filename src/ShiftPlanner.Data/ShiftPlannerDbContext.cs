using Microsoft.EntityFrameworkCore;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data;

public sealed class ShiftPlannerDbContext(DbContextOptions<ShiftPlannerDbContext> options) : DbContext(options)
{
    public DbSet<Role> Roles => Set<Role>();
    public DbSet<Qualification> Qualifications => Set<Qualification>();
    public DbSet<WorkZone> WorkZones => Set<WorkZone>();
    public DbSet<ShiftType> ShiftTypes => Set<ShiftType>();
    public DbSet<Employee> Employees => Set<Employee>();
    public DbSet<EmployeeQualification> EmployeeQualifications => Set<EmployeeQualification>();
    public DbSet<Shift> Shifts => Set<Shift>();
    public DbSet<ShiftAssignment> ShiftAssignments => Set<ShiftAssignment>();
    public DbSet<Unavailability> Unavailabilities => Set<Unavailability>();
    public DbSet<SwapRequest> SwapRequests => Set<SwapRequest>();
    public DbSet<StaffingRequirement> StaffingRequirements => Set<StaffingRequirement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(ShiftPlannerDbContext).Assembly);
}
