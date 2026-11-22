using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class EmployeeQualificationConfiguration : IEntityTypeConfiguration<EmployeeQualification>
{
    public void Configure(EntityTypeBuilder<EmployeeQualification> entity)
    {
        entity.HasKey(x => new { x.EmployeeId, x.QualificationId });

        entity.HasOne(x => x.Employee)
            .WithMany(e => e.Qualifications)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Qualification)
            .WithMany(q => q.Employees)
            .HasForeignKey(x => x.QualificationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
