namespace YardTrack.Domain.Vehicles;

/// <summary>
/// Checks a vehicle in at the gate: validates it, makes sure the same VIN is not already
/// in the terminal, and saves it. The gate-in time is "now" from the clock, in UTC.
/// </summary>
public sealed class VehicleCheckIn
{
    private readonly IVehicleCheckInStore _store;
    private readonly TimeProvider _clock;

    public VehicleCheckIn(IVehicleCheckInStore store, TimeProvider clock)
    {
        _store = store;
        _clock = clock;
    }

    public async Task<VehicleResult> CheckInAsync(
        string? vin,
        string? make,
        string? model,
        Market market,
        int customerId,
        int voyageId,
        CancellationToken cancellationToken = default)
    {
        var result = Vehicle.Create(vin, make, model, market, customerId, voyageId, _clock.GetUtcNow());
        if (!result.IsValid)
        {
            return result;
        }

        if (await _store.IsInTerminalAsync(result.Vehicle.Vin, cancellationToken))
        {
            return VehicleResult.Failure(VehicleError.AlreadyInTerminal);
        }

        // Another user may have checked in the same VIN between the check above and this save.
        if (!await _store.TryAddAsync(result.Vehicle, cancellationToken))
        {
            return VehicleResult.Failure(VehicleError.AlreadyInTerminal);
        }

        return result;
    }
}
