using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Inspections;

/// <summary>Storage used by <see cref="InspectionRecorder"/>. Implemented outside the Domain.</summary>
public interface IInspectionStore
{
    Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a new inspection with its damage lines. Returns false, and saves nothing, when the
    /// vehicle gated out after it was loaded (for example, by another user a moment earlier).
    /// </summary>
    Task<bool> TryAddAsync(Vehicle vehicle, Inspection inspection, CancellationToken cancellationToken);
}
