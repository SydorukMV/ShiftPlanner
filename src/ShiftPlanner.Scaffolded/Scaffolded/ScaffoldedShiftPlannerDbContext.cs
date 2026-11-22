using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace ShiftPlanner.Scaffolded.Scaffolded;

public partial class ScaffoldedShiftPlannerDbContext : DbContext
{
    public ScaffoldedShiftPlannerDbContext(DbContextOptions<ScaffoldedShiftPlannerDbContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Employee> Employees { get; set; }

    public virtual DbSet<EmployeeQualification> EmployeeQualifications { get; set; }

    public virtual DbSet<Qualification> Qualifications { get; set; }

    public virtual DbSet<Role> Roles { get; set; }

    public virtual DbSet<Shift> Shifts { get; set; }

    public virtual DbSet<ShiftAssignment> ShiftAssignments { get; set; }

    public virtual DbSet<ShiftType> ShiftTypes { get; set; }

    public virtual DbSet<StaffingRequirement> StaffingRequirements { get; set; }

    public virtual DbSet<SwapRequest> SwapRequests { get; set; }

    public virtual DbSet<Unavailability> Unavailabilities { get; set; }

    public virtual DbSet<WorkZone> WorkZones { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Employee>(entity =>
        {
            entity.HasIndex(e => e.Email, "IX_Employees_Email").IsUnique();

            entity.HasIndex(e => e.PersonnelNumber, "IX_Employees_PersonnelNumber").IsUnique();

            entity.HasIndex(e => new { e.RoleId, e.FullName }, "IX_Employees_RoleId_FullName");

            entity.Property(e => e.Email).HasMaxLength(254);
            entity.Property(e => e.FullName).HasMaxLength(150);
            entity.Property(e => e.HourlyRate).HasColumnType("decimal(10, 2)");
            entity.Property(e => e.IsActive).HasDefaultValue(true);
            entity.Property(e => e.PersonnelNumber)
                .HasMaxLength(10)
                .IsUnicode(false);

            entity.HasOne(d => d.Role).WithMany(p => p.Employees)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<EmployeeQualification>(entity =>
        {
            entity.HasKey(e => new { e.EmployeeId, e.QualificationId });

            entity.HasIndex(e => e.QualificationId, "IX_EmployeeQualifications_QualificationId");

            entity.HasOne(d => d.Employee).WithMany(p => p.EmployeeQualifications).HasForeignKey(d => d.EmployeeId);

            entity.HasOne(d => d.Qualification).WithMany(p => p.EmployeeQualifications)
                .HasForeignKey(d => d.QualificationId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Qualification>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_Qualifications_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(150);
        });

        modelBuilder.Entity<Role>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_Roles_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(100);
        });

        modelBuilder.Entity<Shift>(entity =>
        {
            entity.HasIndex(e => e.ShiftTypeId, "IX_Shifts_ShiftTypeId");

            entity.HasIndex(e => e.StartsAt, "IX_Shifts_StartsAt");

            entity.HasIndex(e => new { e.WorkZoneId, e.StartsAt }, "IX_Shifts_WorkZoneId_StartsAt");

            entity.Property(e => e.EndsAt).HasPrecision(0);
            entity.Property(e => e.StartsAt).HasPrecision(0);
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.UpdatedAt)
                .HasPrecision(0)
                .HasDefaultValueSql("(sysutcdatetime())");
            entity.Property(e => e.Version)
                .IsRowVersion()
                .IsConcurrencyToken();

            entity.HasOne(d => d.ShiftType).WithMany(p => p.Shifts)
                .HasForeignKey(d => d.ShiftTypeId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.WorkZone).WithMany(p => p.Shifts)
                .HasForeignKey(d => d.WorkZoneId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<ShiftAssignment>(entity =>
        {
            entity.HasKey(e => new { e.ShiftId, e.EmployeeId });

            entity.HasIndex(e => e.EmployeeId, "IX_ShiftAssignments_EmployeeId");

            entity.Property(e => e.AssignedAt).HasPrecision(0);

            entity.HasOne(d => d.Employee).WithMany(p => p.ShiftAssignments)
                .HasForeignKey(d => d.EmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Shift).WithMany(p => p.ShiftAssignments).HasForeignKey(d => d.ShiftId);
        });

        modelBuilder.Entity<ShiftType>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_ShiftTypes_Name").IsUnique();

            entity.Property(e => e.Name).HasMaxLength(50);
        });

        modelBuilder.Entity<StaffingRequirement>(entity =>
        {
            entity.HasIndex(e => e.RoleId, "IX_StaffingRequirements_RoleId");

            entity.HasIndex(e => new { e.WorkZoneId, e.RoleId }, "IX_StaffingRequirements_WorkZoneId_RoleId").IsUnique();

            entity.HasOne(d => d.Role).WithMany(p => p.StaffingRequirements)
                .HasForeignKey(d => d.RoleId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.WorkZone).WithMany(p => p.StaffingRequirements).HasForeignKey(d => d.WorkZoneId);
        });

        modelBuilder.Entity<SwapRequest>(entity =>
        {
            entity.HasIndex(e => e.CounterShiftId, "IX_SwapRequests_CounterShiftId");

            entity.HasIndex(e => e.FromEmployeeId, "IX_SwapRequests_FromEmployeeId");

            entity.HasIndex(e => e.ShiftId, "IX_SwapRequests_ShiftId");

            entity.HasIndex(e => e.Status, "IX_SwapRequests_Status");

            entity.HasIndex(e => e.ToEmployeeId, "IX_SwapRequests_ToEmployeeId");

            entity.Property(e => e.Comment).HasMaxLength(500);
            entity.Property(e => e.CreatedAt).HasPrecision(0);
            entity.Property(e => e.DecidedAt).HasPrecision(0);
            entity.Property(e => e.Status).HasMaxLength(20);
            entity.Property(e => e.Type).HasMaxLength(20);

            entity.HasOne(d => d.CounterShift).WithMany(p => p.SwapRequestCounterShifts).HasForeignKey(d => d.CounterShiftId);

            entity.HasOne(d => d.FromEmployee).WithMany(p => p.SwapRequestFromEmployees)
                .HasForeignKey(d => d.FromEmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull);

            entity.HasOne(d => d.Shift).WithMany(p => p.SwapRequestShifts).HasForeignKey(d => d.ShiftId);

            entity.HasOne(d => d.ToEmployee).WithMany(p => p.SwapRequestToEmployees)
                .HasForeignKey(d => d.ToEmployeeId)
                .OnDelete(DeleteBehavior.ClientSetNull);
        });

        modelBuilder.Entity<Unavailability>(entity =>
        {
            entity.HasIndex(e => new { e.EmployeeId, e.StartsAt }, "IX_Unavailabilities_EmployeeId_StartsAt");

            entity.Property(e => e.EndsAt).HasPrecision(0);
            entity.Property(e => e.Reason).HasMaxLength(300);
            entity.Property(e => e.StartsAt).HasPrecision(0);

            entity.HasOne(d => d.Employee).WithMany(p => p.Unavailabilities).HasForeignKey(d => d.EmployeeId);
        });

        modelBuilder.Entity<WorkZone>(entity =>
        {
            entity.HasIndex(e => e.Name, "IX_WorkZones_Name").IsUnique();

            entity.Property(e => e.Description).HasMaxLength(500);
            entity.Property(e => e.Name).HasMaxLength(100);
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
