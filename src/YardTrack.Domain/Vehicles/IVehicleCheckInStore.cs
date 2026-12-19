namespace YardTrack.Domain.Vehicles;

/// <summary>Storage used by <see cref="VehicleCheckIn"/>. Implemented outside the Domain.</summary>
public interface IVehicleCheckInStore
{
    /// <summary>True when a vehicle with this VIN is gated in and not yet gated out.</summary>
    Task<bool> IsInTerminalAsync(Vin vin, CancellationToken cancellationToken);

    /// <summary>
    /// Saves a new vehicle. Returns false, and saves nothing, when a vehicle with the same VIN
    /// is already in the terminal (for example, saved by another user a moment earlier).
    /// </summary>
    Task<bool> TryAddAsync(Vehicle vehicle, CancellationToken cancellationToken);
}
