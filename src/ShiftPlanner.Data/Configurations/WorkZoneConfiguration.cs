using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class WorkZoneConfiguration : IEntityTypeConfiguration<WorkZone>
{
    public void Configure(EntityTypeBuilder<WorkZone> entity)
    {
        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.Property(x => x.Description).HasMaxLength(500);
        entity.HasIndex(x => x.Name).IsUnique();
        entity.HasData(
            new WorkZone { Id = 1, Name = "Каса", Description = "Касова зона біля виходу" },
            new WorkZone { Id = 2, Name = "Торговий зал", Description = "Консультування покупців і викладка товару" },
            new WorkZone { Id = 3, Name = "Склад", Description = "Приймання та відвантаження товару" });
    }
}
