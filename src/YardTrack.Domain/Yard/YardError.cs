using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Yard;

/// <summary>Why a yard operation was rejected. When several rules fail, the first one in this order is reported.</summary>
public enum YardError
{
    /// <summary>No vehicle with this id.</summary>
    VehicleNotFound,

    /// <summary>The vehicle has already gated out.</summary>
    VehicleNotInTerminal,

    /// <summary>Park: the vehicle is already in a slot; use Move instead.</summary>
    AlreadyParked,

    /// <summary>Move: the vehicle is not in any slot; use Park instead.</summary>
    NotParked,

    /// <summary>No slot with this id.</summary>
    SlotNotFound,

    /// <summary>Move: the target slot is the slot the vehicle is already in.</summary>
    SameSlot,

    /// <summary>Another vehicle is in the slot (possibly parked by another user a moment earlier).</summary>
    SlotOccupied,

    /// <summary><see cref="Vehicle.GateOut"/> rejected the gate-out; see <see cref="YardResult.VehicleError"/>.</summary>
    GateOutRejected,

    /// <summary>Another user changed this vehicle's slot or gated it out between loading and saving.</summary>
    ChangedByAnotherUser,
}
