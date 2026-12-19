using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Voyages;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class VoyageConfiguration : IEntityTypeConfiguration<Voyage>
{
    public void Configure(EntityTypeBuilder<Voyage> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.VesselName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(v => v.VoyageNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(v => new { v.VesselName, v.VoyageNumber })
            .IsUnique();
    }
}
