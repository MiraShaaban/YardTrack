namespace YardTrack.Domain.Yard;

/// <summary>
/// One period a vehicle spent in one slot: the yard history. A move closes the current
/// assignment (sets <see cref="ReleasedAt"/>) and starts a new one; rows are never deleted
/// and a release time is never overwritten.
/// </summary>
public class SlotAssignment
{
    // For EF Core only.
    private SlotAssignment()
    {
    }

    private SlotAssignment(int vehicleId, int yardSlotId, DateTimeOffset assignedAt)
    {
        VehicleId = vehicleId;
        YardSlotId = yardSlotId;
        AssignedAt = assignedAt;
    }

    public int Id { get; private set; }

    public int VehicleId { get; private set; }

    public int YardSlotId { get; private set; }

    public DateTimeOffset AssignedAt { get; private set; }

    /// <summary>Null while the vehicle is still in this slot.</summary>
    public DateTimeOffset? ReleasedAt { get; private set; }

    /// <summary>The vehicle is in this slot now.</summary>
    public bool IsCurrent => ReleasedAt is null;

    /// <summary>A new current assignment. The rules (vehicle in terminal, slot free) are checked by <see cref="YardOperations"/>.</summary>
    public static SlotAssignment Start(int vehicleId, int yardSlotId, DateTimeOffset at) => new(vehicleId, yardSlotId, at);

    /// <summary>
    /// Closes this assignment. <see cref="YardOperations"/> calls it only on the current assignment,
    /// so releasing twice, or before the assignment started, is a programming error and throws.
    /// </summary>
    public void Release(DateTimeOffset at)
    {
        if (ReleasedAt is not null)
        {
            throw new InvalidOperationException("This slot assignment is already released; a release time is never overwritten.");
        }

        if (at < AssignedAt)
        {
            throw new InvalidOperationException("A slot assignment cannot be released before it was assigned.");
        }

        ReleasedAt = at;
    }
}
