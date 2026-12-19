namespace YardTrack.Domain.Vehicles;

/// <summary>Why a vehicle operation was rejected. When several rules fail, the first one in this order is reported.</summary>
public enum VehicleError
{
    /// <summary>The VIN was rejected; see <see cref="VehicleResult.VinError"/> for the reason.</summary>
    InvalidVin,

    /// <summary>Make was null, empty or only whitespace.</summary>
    MakeEmpty,

    /// <summary>Make is longer than <see cref="Vehicle.MakeMaxLength"/> after trimming.</summary>
    MakeTooLong,

    /// <summary>Model was null, empty or only whitespace.</summary>
    ModelEmpty,

    /// <summary>Model is longer than <see cref="Vehicle.ModelMaxLength"/> after trimming.</summary>
    ModelTooLong,

    /// <summary>No customer was chosen (customer id is zero or negative).</summary>
    CustomerRequired,

    /// <summary>No voyage was chosen (voyage id is zero or negative).</summary>
    VoyageRequired,

    /// <summary>A vehicle with the same VIN is already in the terminal (gated in, not gated out).</summary>
    AlreadyInTerminal,

    /// <summary>Gate-out time is earlier than gate-in time.</summary>
    GateOutBeforeGateIn,

    /// <summary>The vehicle has already gated out; the gate-out time is never overwritten.</summary>
    AlreadyGatedOut,
}
