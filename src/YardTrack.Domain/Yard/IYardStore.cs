using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Yard;

/// <summary>Storage used by <see cref="YardOperations"/>. Implemented outside the Domain. Each Try method is one save.</summary>
public interface IYardStore
{
    Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken);

    Task<bool> SlotExistsAsync(int yardSlotId, CancellationToken cancellationToken);

    /// <summary>True when the slot has a current assignment.</summary>
    Task<bool> IsSlotOccupiedAsync(int yardSlotId, CancellationToken cancellationToken);

    /// <summary>The vehicle's assignment with no release time, or null when it is not parked.</summary>
    Task<SlotAssignment?> FindCurrentAssignmentAsync(int vehicleId, CancellationToken cancellationToken);

    /// <summary>Adds the first assignment of a vehicle. Fails if the vehicle gated out meanwhile.</summary>
    Task<YardSaveOutcome> TryParkAsync(Vehicle vehicle, SlotAssignment added, CancellationToken cancellationToken);

    /// <summary>Saves the released assignment and adds the new one together.</summary>
    Task<YardSaveOutcome> TryMoveAsync(SlotAssignment released, SlotAssignment added, CancellationToken cancellationToken);

    /// <summary>Saves the gate-out time and, when the vehicle was parked, the released assignment together.</summary>
    Task<YardSaveOutcome> TryGateOutAsync(Vehicle vehicle, SlotAssignment? released, CancellationToken cancellationToken);
}
