namespace YardTrack.Domain.Yard;

/// <summary>Result of one save in <see cref="IYardStore"/>. On anything but <see cref="Saved"/>, nothing was saved.</summary>
public enum YardSaveOutcome
{
    Saved,

    /// <summary>The slot already has a current assignment (unique index).</summary>
    SlotTaken,

    /// <summary>The vehicle already has a current assignment (unique index).</summary>
    VehicleAlreadyParked,

    /// <summary>The current assignment was already released, or the vehicle already gated out, by someone else.</summary>
    ChangedByAnotherUser,
}
