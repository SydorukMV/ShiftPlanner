using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class ShiftTypeConfiguration : IEntityTypeConfiguration<ShiftType>
{
    public void Configure(EntityTypeBuilder<ShiftType> entity)
    {
        entity.Property(x => x.Name).HasMaxLength(50).IsRequired();
        entity.HasIndex(x => x.Name).IsUnique();
        entity.ToTable(t => t.HasCheckConstraint("CK_ShiftTypes_Duration", "[DurationHours] BETWEEN 1 AND 12"));
        entity.HasData(
            new ShiftType { Id = 1, Name = "Ранкова", StartTime = new TimeOnly(6, 0), DurationHours = 8 },
            new ShiftType { Id = 2, Name = "Денна", StartTime = new TimeOnly(14, 0), DurationHours = 8 },
            new ShiftType { Id = 3, Name = "Нічна", StartTime = new TimeOnly(22, 0), DurationHours = 8 });
    }
}
