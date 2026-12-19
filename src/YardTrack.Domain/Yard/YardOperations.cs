using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Yard;

/// <summary>
/// Parks, moves and gates out vehicles. Every change adds history: a move or gate-out closes the
/// current slot assignment and never deletes or rewrites it. "Now" comes from the clock, in UTC.
/// </summary>
public sealed class YardOperations
{
    private readonly IYardStore _store;
    private readonly TimeProvider _clock;

    public YardOperations(IYardStore store, TimeProvider clock)
    {
        _store = store;
        _clock = clock;
    }

    /// <summary>Puts a vehicle that is in the terminal and not parked into a free slot.</summary>
    public async Task<YardResult> ParkAsync(int vehicleId, int yardSlotId, CancellationToken cancellationToken = default)
    {
        var vehicle = await _store.FindVehicleAsync(vehicleId, cancellationToken);
        if (vehicle is null)
        {
            return YardResult.Failure(YardError.VehicleNotFound);
        }

        if (!vehicle.IsInTerminal)
        {
            return YardResult.Failure(YardError.VehicleNotInTerminal);
        }

        if (await _store.FindCurrentAssignmentAsync(vehicleId, cancellationToken) is not null)
        {
            return YardResult.Failure(YardError.AlreadyParked);
        }

        var slotError = await CheckSlotIsFreeAsync(yardSlotId, cancellationToken);
        if (slotError is not null)
        {
            return YardResult.Failure(slotError.Value);
        }

        var added = SlotAssignment.Start(vehicleId, yardSlotId, _clock.GetUtcNow());

        // Another user may have taken the slot, parked this vehicle or gated it out since the checks above.
        return FromSave(await _store.TryParkAsync(vehicle, added, cancellationToken));
    }

    /// <summary>Moves a parked vehicle to another free slot: closes the current assignment and adds a new one.</summary>
    public async Task<YardResult> MoveAsync(int vehicleId, int toYardSlotId, CancellationToken cancellationToken = default)
    {
        var vehicle = await _store.FindVehicleAsync(vehicleId, cancellationToken);
        if (vehicle is null)
        {
            return YardResult.Failure(YardError.VehicleNotFound);
        }

        if (!vehicle.IsInTerminal)
        {
            return YardResult.Failure(YardError.VehicleNotInTerminal);
        }

        var current = await _store.FindCurrentAssignmentAsync(vehicleId, cancellationToken);
        if (current is null)
        {
            return YardResult.Failure(YardError.NotParked);
        }

        if (!await _store.SlotExistsAsync(toYardSlotId, cancellationToken))
        {
            return YardResult.Failure(YardError.SlotNotFound);
        }

        if (current.YardSlotId == toYardSlotId)
        {
            return YardResult.Failure(YardError.SameSlot);
        }

        if (await _store.IsSlotOccupiedAsync(toYardSlotId, cancellationToken))
        {
            return YardResult.Failure(YardError.SlotOccupied);
        }

        var now = _clock.GetUtcNow();
        current.Release(now);
        var added = SlotAssignment.Start(vehicleId, toYardSlotId, now);

        return FromSave(await _store.TryMoveAsync(current, added, cancellationToken));
    }

    /// <summary>
    /// Gates a vehicle out with <see cref="Vehicle.GateOut"/> and, if it is parked, releases its slot
    /// in the same save. A vehicle that was never parked can gate out too.
    /// </summary>
    public async Task<YardResult> GateOutAsync(int vehicleId, CancellationToken cancellationToken = default)
    {
        var vehicle = await _store.FindVehicleAsync(vehicleId, cancellationToken);
        if (vehicle is null)
        {
            return YardResult.Failure(YardError.VehicleNotFound);
        }

        if (!vehicle.IsInTerminal)
        {
            return YardResult.Failure(YardError.VehicleNotInTerminal);
        }

        var current = await _store.FindCurrentAssignmentAsync(vehicleId, cancellationToken);

        var now = _clock.GetUtcNow();
        var gateOutError = vehicle.GateOut(now);
        if (gateOutError is not null)
        {
            return YardResult.GateOutRejected(gateOutError.Value);
        }

        current?.Release(now);

        return FromSave(await _store.TryGateOutAsync(vehicle, current, cancellationToken));
    }

    private async Task<YardError?> CheckSlotIsFreeAsync(int yardSlotId, CancellationToken cancellationToken)
    {
        if (!await _store.SlotExistsAsync(yardSlotId, cancellationToken))
        {
            return YardError.SlotNotFound;
        }

        if (await _store.IsSlotOccupiedAsync(yardSlotId, cancellationToken))
        {
            return YardError.SlotOccupied;
        }

        return null;
    }

    private static YardResult FromSave(YardSaveOutcome outcome) => outcome switch
    {
        YardSaveOutcome.Saved => YardResult.Success(),
        YardSaveOutcome.SlotTaken => YardResult.Failure(YardError.SlotOccupied),
        YardSaveOutcome.VehicleAlreadyParked => YardResult.Failure(YardError.AlreadyParked),
        YardSaveOutcome.ChangedByAnotherUser => YardResult.Failure(YardError.ChangedByAnotherUser),
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome, "Unknown save outcome."),
    };
}
