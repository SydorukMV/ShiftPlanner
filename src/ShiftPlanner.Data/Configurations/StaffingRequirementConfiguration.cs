using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class StaffingRequirementConfiguration : IEntityTypeConfiguration<StaffingRequirement>
{
    public void Configure(EntityTypeBuilder<StaffingRequirement> entity)
    {
        entity.HasIndex(x => new { x.WorkZoneId, x.RoleId }).IsUnique();

        entity.HasOne(x => x.WorkZone)
            .WithMany()
            .HasForeignKey(x => x.WorkZoneId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.Role)
            .WithMany()
            .HasForeignKey(x => x.RoleId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(t => t.HasCheckConstraint("CK_StaffingRequirements_MinEmployees", "[MinEmployees] BETWEEN 1 AND 20"));

        entity.HasData(
            new StaffingRequirement { Id = 1, WorkZoneId = 1, RoleId = 1, MinEmployees = 2 },
            new StaffingRequirement { Id = 2, WorkZoneId = 2, RoleId = 2, MinEmployees = 1 },
            new StaffingRequirement { Id = 3, WorkZoneId = 3, RoleId = 3, MinEmployees = 1 });
    }
}
