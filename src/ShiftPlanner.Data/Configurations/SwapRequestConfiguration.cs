using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class SwapRequestConfiguration : IEntityTypeConfiguration<SwapRequest>
{
    public void Configure(EntityTypeBuilder<SwapRequest> entity)
    {
        entity.Property(x => x.Type).HasConversion<string>().HasMaxLength(20);
        entity.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        entity.Property(x => x.Comment).HasMaxLength(500);
        entity.Property(x => x.CreatedAt).HasPrecision(0);
        entity.Property(x => x.DecidedAt).HasPrecision(0);
        entity.HasIndex(x => x.Status);

        entity.HasOne(x => x.Shift)
            .WithMany()
            .HasForeignKey(x => x.ShiftId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasOne(x => x.CounterShift)
            .WithMany()
            .HasForeignKey(x => x.CounterShiftId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.FromEmployee)
            .WithMany()
            .HasForeignKey(x => x.FromEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(x => x.ToEmployee)
            .WithMany()
            .HasForeignKey(x => x.ToEmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.ToTable(t =>
        {
            t.HasCheckConstraint("CK_SwapRequests_Employees", "[FromEmployeeId] <> [ToEmployeeId]");
            t.HasCheckConstraint("CK_SwapRequests_CounterShift",
                "([Type] = 'Swap' AND [CounterShiftId] IS NOT NULL) OR ([Type] = 'Transfer' AND [CounterShiftId] IS NULL)");
        });
    }
}
