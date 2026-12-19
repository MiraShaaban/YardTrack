using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Yard;

namespace YardTrack.Infrastructure.Configurations;

internal sealed class SlotAssignmentConfiguration : IEntityTypeConfiguration<SlotAssignment>
{
    public const string SlotCurrentIndexName = "IX_SlotAssignments_YardSlotId_Current";
    public const string VehicleCurrentIndexName = "IX_SlotAssignments_VehicleId_Current";
    public const string VehicleHistoryIndexName = "IX_SlotAssignments_VehicleId";

    public void Configure(EntityTypeBuilder<SlotAssignment> builder)
    {
        builder.HasKey(a => a.Id);

        // UPDATE ... WHERE [ReleasedAt] IS NULL: closing an assignment someone else already closed fails.
        builder.Property(a => a.ReleasedAt)
            .IsConcurrencyToken();

        builder.Ignore(a => a.IsCurrent);

        // One vehicle per slot, one slot per vehicle, at a time. Released rows are history and don't count.
        // Named indexes (HasIndex with a name), because VehicleId has two indexes: EF Core merges
        // unnamed indexes on the same columns into one.
        builder.HasIndex(a => a.YardSlotId, SlotCurrentIndexName)
            .IsUnique()
            .HasFilter("[ReleasedAt] IS NULL");

        builder.HasIndex(a => a.VehicleId, VehicleCurrentIndexName)
            .IsUnique()
            .HasFilter("[ReleasedAt] IS NULL");

        // Plain index for the move history, which reads released rows too (the filtered one can't).
        builder.HasIndex(a => a.VehicleId, VehicleHistoryIndexName);

        builder.HasOne<Vehicle>()
            .WithMany()
            .HasForeignKey(a => a.VehicleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne<YardSlot>()
            .WithMany()
            .HasForeignKey(a => a.YardSlotId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
