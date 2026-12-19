using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Yard;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class YardSlotConfiguration : IEntityTypeConfiguration<YardSlot>
{
    public void Configure(EntityTypeBuilder<YardSlot> builder)
    {
        builder.HasKey(s => s.Id);

        builder.Property(s => s.Row)
            .IsRequired()
            .HasMaxLength(YardSlot.RowMaxLength);

        builder.Ignore(s => s.Label);

        builder.HasIndex(s => new { s.Row, s.Number })
            .IsUnique();
    }
}
