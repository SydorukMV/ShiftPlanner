using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class EmployeeConfiguration : IEntityTypeConfiguration<Employee>
{
    public void Configure(EntityTypeBuilder<Employee> entity)
    {
        entity.Property(x => x.PersonnelNumber).HasMaxLength(10).IsUnicode(false).IsRequired();
        entity.Property(x => x.FullName).HasMaxLength(150).IsRequired();
        entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
        entity.Property(x => x.HourlyRate).HasPrecision(10, 2);
        entity.Property(x => x.IsActive).HasDefaultValue(true);

        entity.HasIndex(x => x.PersonnelNumber).IsUnique();
        entity.HasIndex(x => x.Email).IsUnique();
        entity.HasIndex(x => new { x.RoleId, x.FullName });

        entity.HasOne(x => x.Role)
            .WithMany(r => r.Employees)
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Employees_HourlyRate", "[HourlyRate] >= 0");
            t.HasCheckConstraint("CK_Employees_MaxWeeklyHours", "[MaxWeeklyHours] BETWEEN 1 AND 60");
        });
    }
}
