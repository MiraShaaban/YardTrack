using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Inspections;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class InspectionConfiguration : IEntityTypeConfiguration<Inspection>
{
    public void Configure(EntityTypeBuilder<Inspection> builder)
    {
        builder.HasKey(i => i.Id);

        // Stored as text: readable in SQL, and reordering the enum can't silently change existing rows.
        builder.Property(i => i.Type)
            .HasConversion<string>()
            .HasMaxLength(20);

        builder.Property(i => i.Inspector)
            .IsRequired()
            .HasMaxLength(Inspection.InspectorMaxLength);

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(i => i.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Signed-off inspections are never deleted, so no cascade to their lines.
        builder.HasMany(i => i.DamageLines)
            .WithOne()
            .HasForeignKey(l => l.InspectionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Navigation(i => i.DamageLines)
            .UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
