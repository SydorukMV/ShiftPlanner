using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class UnavailabilityConfiguration : IEntityTypeConfiguration<Unavailability>
{
    public void Configure(EntityTypeBuilder<Unavailability> entity)
    {
        entity.Property(x => x.StartsAt).HasPrecision(0);
        entity.Property(x => x.EndsAt).HasPrecision(0);
        entity.Property(x => x.Reason).HasMaxLength(300).IsRequired();
        entity.HasIndex(x => new { x.EmployeeId, x.StartsAt });

        entity.HasOne(x => x.Employee)
            .WithMany(e => e.Unavailabilities)
            .HasForeignKey(x => x.EmployeeId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.ToTable(t => t.HasCheckConstraint("CK_Unavailabilities_Period", "[EndsAt] > [StartsAt]"));
    }
}
