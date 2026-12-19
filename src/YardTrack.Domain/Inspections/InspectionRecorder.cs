namespace YardTrack.Domain.Inspections;

/// <summary>
/// Records (signs off) an inspection of a vehicle that is in the terminal. The inspection time is
/// "now" from the clock, in UTC. Nothing is ever edited: a correction is recorded as a new inspection.
/// </summary>
public sealed class InspectionRecorder
{
    private readonly IInspectionStore _store;
    private readonly TimeProvider _clock;

    public InspectionRecorder(IInspectionStore store, TimeProvider clock)
    {
        _store = store;
        _clock = clock;
    }

    public async Task<InspectionResult> RecordAsync(
        int vehicleId,
        InspectionType type,
        string? inspector,
        IReadOnlyList<DamageLineInput> lines,
        CancellationToken cancellationToken = default)
    {
        var vehicle = await _store.FindVehicleAsync(vehicleId, cancellationToken);
        if (vehicle is null)
        {
            return InspectionResult.Failure(InspectionError.VehicleNotFound);
        }

        if (!vehicle.IsInTerminal)
        {
            return InspectionResult.Failure(InspectionError.VehicleNotInTerminal);
        }

        var result = Inspection.Create(vehicleId, type, inspector, lines, _clock.GetUtcNow());
        if (!result.IsValid)
        {
            return result;
        }

        // Another user may have gated the vehicle out since it was loaded.
        if (!await _store.TryAddAsync(vehicle, result.Inspection, cancellationToken))
        {
            return InspectionResult.Failure(InspectionError.ChangedByAnotherUser);
        }

        return result;
    }
}
