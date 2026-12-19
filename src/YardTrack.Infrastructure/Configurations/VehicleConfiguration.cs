using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Customers;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Voyages;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class VehicleConfiguration : IEntityTypeConfiguration<Vehicle>
{
    public void Configure(EntityTypeBuilder<Vehicle> builder)
    {
        builder.HasKey(v => v.Id);

        builder.Property(v => v.Vin)
            .HasConversion(vin => vin.Value, value => VinConverter.FromDatabase(value))
            .IsRequired()
            .HasMaxLength(17)
            .IsFixedLength()
            .IsUnicode(false);

        builder.Property(v => v.Make)
            .IsRequired()
            .HasMaxLength(Vehicle.MakeMaxLength);

        builder.Property(v => v.Model)
            .IsRequired()
            .HasMaxLength(Vehicle.ModelMaxLength);

        builder.Property(v => v.Market)
            .HasConversion<string>()
            .HasMaxLength(20);

        // UPDATE ... WHERE [GateOutAt] IS NULL: a second gate-out by another user fails instead of overwriting.
        builder.Property(v => v.GateOutAt)
            .IsConcurrencyToken();

        builder.Ignore(v => v.IsInTerminal);

        // The same VIN cannot be in the terminal twice at the same time; old visits are allowed.
        builder.HasIndex(v => v.Vin)
            .IsUnique()
            .HasFilter("[GateOutAt] IS NULL")
            .HasDatabaseName("IX_Vehicles_Vin_InTerminal");

        builder.HasOne<Customer>()
            .WithMany()
            .HasForeignKey(v => v.CustomerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<Voyage>()
            .WithMany()
            .HasForeignKey(v => v.VoyageId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
