using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class ShiftConfiguration : IEntityTypeConfiguration<Shift>
{
    public void Configure(EntityTypeBuilder<Shift> entity)
    {
        entity.Property(x => x.StartsAt).HasPrecision(0);
        entity.Property(x => x.EndsAt).HasPrecision(0);
        entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        entity.Property(x => x.UpdatedAt).HasPrecision(0).HasDefaultValueSql("SYSUTCDATETIME()");
        entity.Property(x => x.Version).IsRowVersion();

        entity.HasIndex(x => new { x.WorkZoneId, x.StartsAt });
        entity.HasIndex(x => x.StartsAt);

        entity.HasOne(x => x.WorkZone)
            .WithMany(z => z.Shifts)
            .HasForeignKey(x => x.WorkZoneId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.ShiftType)
            .WithMany(t => t.Shifts)
            .HasForeignKey(x => x.ShiftTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_Shifts_Period", "[EndsAt] > [StartsAt]");
            t.HasCheckConstraint("CK_Shifts_RequiredEmployees", "[RequiredEmployees] BETWEEN 1 AND 20");
        });
    }
}
