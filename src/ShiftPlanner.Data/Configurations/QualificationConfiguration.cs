using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ShiftPlanner.Data.Entities;

namespace ShiftPlanner.Data.Configurations;

public sealed class QualificationConfiguration : IEntityTypeConfiguration<Qualification>
{
    public void Configure(EntityTypeBuilder<Qualification> entity)
    {
        entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
        entity.HasIndex(x => x.Name).IsUnique();
        entity.HasData(
            new Qualification { Id = 1, Name = "Робота з касовим апаратом" },
            new Qualification { Id = 2, Name = "Керування навантажувачем" },
            new Qualification { Id = 3, Name = "Перша медична допомога" },
            new Qualification { Id = 4, Name = "Санітарна книжка" });
    }
}
