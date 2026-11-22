using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class RoleConfiguration : IEntityTypeConfiguration<Role>
{
    public void Configure(EntityTypeBuilder<Role> entity)
    {
        entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
        entity.HasIndex(x => x.Name).IsUnique();
        entity.HasData(
            new Role { Id = 1, Name = "Касир" },
            new Role { Id = 2, Name = "Продавець-консультант" },
            new Role { Id = 3, Name = "Комірник" },
            new Role { Id = 4, Name = "Старший зміни" });
    }
}
