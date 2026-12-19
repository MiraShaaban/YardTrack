using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Inspections;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class DamageLineConfiguration : IEntityTypeConfiguration<DamageLine>
{
    public void Configure(EntityTypeBuilder<DamageLine> builder)
    {
        builder.HasKey(l => l.Id);

        builder.Property(l => l.AreaCode)
            .IsRequired()
            .HasMaxLength(DamageLine.CodeLength)
            .IsFixedLength()
            .IsUnicode(false);

        builder.Property(l => l.TypeCode)
            .IsRequired()
            .HasMaxLength(DamageLine.CodeLength)
            .IsFixedLength()
            .IsUnicode(false);

        builder.Property(l => l.Note)
            .HasMaxLength(DamageLine.NoteMaxLength);

        // The same area + type cannot appear twice in one inspection. InspectionId comes first,
        // so this index also serves the foreign key.
        builder.HasIndex(l => new { l.InspectionId, l.AreaCode, l.TypeCode })
            .IsUnique();
    }
}
