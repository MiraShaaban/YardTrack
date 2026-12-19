using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Yard;

namespace YardTrack.Domain.Tests.Yard;

public class YardOperationsTests
{
    private const string ValidNaVin = "1M8GDM9AXKP042788";

    private const int VehicleId = 7;
    private const int OtherVehicleId = 8;
    private const int SlotA1 = 1;
    private const int SlotA2 = 2;
    private const int MissingId = 999;

    private static readonly DateTimeOffset GateIn = new(2026, 12, 19, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Parked = GateIn.AddHours(1);
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 22, 30, 0, TimeSpan.Zero);

    private readonly FakeYardStore _store = new();
    private readonly FixedTimeProvider _clock = new(Now);
    private readonly YardOperations _yard;

    public YardOperationsTests()
    {
        _store.Vehicles[VehicleId] = NewVehicle();
        _store.Vehicles[OtherVehicleId] = NewVehicle("1M8GDM9AXKP042796");
        _store.Slots.Add(SlotA1);
        _store.Slots.Add(SlotA2);
        _yard = new YardOperations(_store, _clock);
    }

    private static Vehicle NewVehicle(string vin = ValidNaVin)
    {
        var result = Vehicle.Create(vin, "Ford", "Mustang", Market.Other, customerId: 1, voyageId: 2, GateIn);
        Assert.True(result.IsValid);
        return result.Vehicle;
    }

    private SlotAssignment ParkedBefore(int vehicleId, int slotId)
    {
        var assignment = SlotAssignment.Start(vehicleId, slotId, Parked);
        _store.Assignments.Add(assignment);
        return assignment;
    }

    private void GatedOutBefore(int vehicleId) => Assert.Null(_store.Vehicles[vehicleId].GateOut(Parked));

    // ---------- Park ----------

    [Fact]
    public async Task Park_FreeSlot_AddsCurrentAssignmentAtClockNowInUtc()
    {
        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.True(result.IsSuccess);
        var added = Assert.Single(_store.Parked);
        Assert.Equal(VehicleId, added.VehicleId);
        Assert.Equal(SlotA1, added.YardSlotId);
        Assert.Equal(Now, added.AssignedAt);
        Assert.Equal(TimeSpan.Zero, added.AssignedAt.Offset);
        Assert.Null(added.ReleasedAt);
        Assert.Same(_store.Vehicles[VehicleId], _store.ParkedVehicle);
    }

    [Fact]
    public async Task Park_UnknownVehicle_ReturnsVehicleNotFound()
    {
        var result = await _yard.ParkAsync(MissingId, SlotA1);

        Assert.Equal(YardError.VehicleNotFound, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Park_UnknownVehicleAndUnknownSlot_ReportsVehicleFirst()
    {
        var result = await _yard.ParkAsync(MissingId, MissingId);

        Assert.Equal(YardError.VehicleNotFound, result.Error);
    }

    [Fact]
    public async Task Park_GatedOutVehicle_ReturnsVehicleNotInTerminal()
    {
        GatedOutBefore(VehicleId);

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.VehicleNotInTerminal, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Park_UnknownSlot_ReturnsSlotNotFound()
    {
        var result = await _yard.ParkAsync(VehicleId, MissingId);

        Assert.Equal(YardError.SlotNotFound, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Park_SlotTakenByAnotherVehicle_ReturnsSlotOccupied()
    {
        ParkedBefore(OtherVehicleId, SlotA1);

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.SlotOccupied, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Park_SlotReleasedEarlier_IsFreeAgain()
    {
        ParkedBefore(OtherVehicleId, SlotA1).Release(Parked.AddMinutes(5));

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.True(result.IsSuccess);
        Assert.Single(_store.Parked);
    }

    [Fact]
    public async Task Park_VehicleAlreadyParked_ReturnsAlreadyParked()
    {
        ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.ParkAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.AlreadyParked, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Park_VehicleAlreadyParkedAndSlotOccupied_ReportsAlreadyParkedFirst()
    {
        ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.AlreadyParked, result.Error);
    }

    [Fact]
    public async Task Park_SlotTakenByAnotherUserAtTheSameMoment_ReturnsSlotOccupied()
    {
        // The checks pass, but the database rejects the save (unique index on the slot).
        _store.NextOutcome = YardSaveOutcome.SlotTaken;

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.SlotOccupied, result.Error);
        Assert.Empty(_store.Parked);
    }

    [Fact]
    public async Task Park_VehicleParkedByAnotherUserAtTheSameMoment_ReturnsAlreadyParked()
    {
        _store.NextOutcome = YardSaveOutcome.VehicleAlreadyParked;

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.AlreadyParked, result.Error);
        Assert.Empty(_store.Parked);
    }

    [Fact]
    public async Task Park_VehicleGatedOutByAnotherUserAtTheSameMoment_ReturnsChangedByAnotherUser()
    {
        _store.NextOutcome = YardSaveOutcome.ChangedByAnotherUser;

        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.ChangedByAnotherUser, result.Error);
        Assert.Empty(_store.Parked);
    }

    // ---------- Move ----------

    [Fact]
    public async Task Move_ToFreeSlot_ReleasesCurrentAndAddsNewAtTheSameInstant()
    {
        var current = ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.True(result.IsSuccess);
        var (released, added) = Assert.Single(_store.Moved);

        Assert.Same(current, released);
        Assert.Equal(SlotA1, released.YardSlotId);
        Assert.Equal(Parked, released.AssignedAt);
        Assert.Equal(Now, released.ReleasedAt);

        Assert.Equal(VehicleId, added.VehicleId);
        Assert.Equal(SlotA2, added.YardSlotId);
        Assert.Equal(Now, added.AssignedAt);
        Assert.Null(added.ReleasedAt);
    }

    [Fact]
    public async Task Move_UnknownVehicle_ReturnsVehicleNotFound()
    {
        var result = await _yard.MoveAsync(MissingId, SlotA2);

        Assert.Equal(YardError.VehicleNotFound, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_GatedOutVehicle_ReturnsVehicleNotInTerminal()
    {
        GatedOutBefore(VehicleId);

        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.VehicleNotInTerminal, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_VehicleNotParked_ReturnsNotParked()
    {
        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.NotParked, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_ToSameSlot_ReturnsSameSlotNotSlotOccupied()
    {
        var current = ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.MoveAsync(VehicleId, SlotA1);

        Assert.Equal(YardError.SameSlot, result.Error);
        Assert.Null(current.ReleasedAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_ToUnknownSlot_ReturnsSlotNotFound()
    {
        var current = ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.MoveAsync(VehicleId, MissingId);

        Assert.Equal(YardError.SlotNotFound, result.Error);
        Assert.Null(current.ReleasedAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_ToOccupiedSlot_ReturnsSlotOccupiedAndKeepsCurrent()
    {
        var current = ParkedBefore(VehicleId, SlotA1);
        ParkedBefore(OtherVehicleId, SlotA2);

        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.SlotOccupied, result.Error);
        Assert.Null(current.ReleasedAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Move_TargetTakenByAnotherUserAtTheSameMoment_ReturnsSlotOccupied()
    {
        ParkedBefore(VehicleId, SlotA1);
        _store.NextOutcome = YardSaveOutcome.SlotTaken;

        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.SlotOccupied, result.Error);
        Assert.Empty(_store.Moved);
    }

    [Fact]
    public async Task Move_VehicleMovedOrGatedOutByAnotherUser_ReturnsChangedByAnotherUser()
    {
        ParkedBefore(VehicleId, SlotA1);
        _store.NextOutcome = YardSaveOutcome.ChangedByAnotherUser;

        var result = await _yard.MoveAsync(VehicleId, SlotA2);

        Assert.Equal(YardError.ChangedByAnotherUser, result.Error);
        Assert.Empty(_store.Moved);
    }

    // ---------- Gate-out ----------

    [Fact]
    public async Task GateOut_ParkedVehicle_SetsGateOutAndReleasesSlotInOneSave()
    {
        var current = ParkedBefore(VehicleId, SlotA1);

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, _store.SaveCalls);
        var (vehicle, released) = Assert.Single(_store.GatedOut);
        Assert.Same(_store.Vehicles[VehicleId], vehicle);
        Assert.Equal(Now, vehicle.GateOutAt);
        Assert.False(vehicle.IsInTerminal);
        Assert.Same(current, released);
        Assert.Equal(Now, current.ReleasedAt);
    }

    [Fact]
    public async Task GateOut_VehicleNeverParked_IsAllowedAndReleasesNothing()
    {
        var result = await _yard.GateOutAsync(VehicleId);

        Assert.True(result.IsSuccess);
        var (vehicle, released) = Assert.Single(_store.GatedOut);
        Assert.Equal(Now, vehicle.GateOutAt);
        Assert.Null(released);
    }

    [Fact]
    public async Task GateOut_UnknownVehicle_ReturnsVehicleNotFound()
    {
        var result = await _yard.GateOutAsync(MissingId);

        Assert.Equal(YardError.VehicleNotFound, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task GateOut_AlreadyGatedOut_ReturnsVehicleNotInTerminalAndKeepsFirstTime()
    {
        GatedOutBefore(VehicleId);

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.Equal(YardError.VehicleNotInTerminal, result.Error);
        Assert.Equal(Parked, _store.Vehicles[VehicleId].GateOutAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task GateOut_AtExactlyGateInTime_IsAllowed()
    {
        _clock.Now = GateIn;

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.True(result.IsSuccess);
        Assert.Equal(GateIn, _store.Vehicles[VehicleId].GateOutAt);
    }

    [Fact]
    public async Task GateOut_ClockBeforeGateIn_ReturnsGateOutRejectedAndChangesNothing()
    {
        _clock.Now = GateIn.AddTicks(-1);

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.False(result.IsSuccess);
        Assert.Equal(YardError.GateOutRejected, result.Error);
        Assert.Equal(VehicleError.GateOutBeforeGateIn, result.VehicleError);
        Assert.Null(_store.Vehicles[VehicleId].GateOutAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task GateOut_ParkedAndClockBeforeGateIn_KeepsSlotAssignment()
    {
        var current = ParkedBefore(VehicleId, SlotA1);
        _clock.Now = GateIn.AddTicks(-1);

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.Equal(YardError.GateOutRejected, result.Error);
        Assert.Null(current.ReleasedAt);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task GateOut_ChangedByAnotherUserAtTheSameMoment_ReturnsChangedByAnotherUser()
    {
        ParkedBefore(VehicleId, SlotA1);
        _store.NextOutcome = YardSaveOutcome.ChangedByAnotherUser;

        var result = await _yard.GateOutAsync(VehicleId);

        Assert.Equal(YardError.ChangedByAnotherUser, result.Error);
        Assert.Empty(_store.GatedOut);
    }

    [Fact]
    public async Task Success_HasNoErrors()
    {
        var result = await _yard.ParkAsync(VehicleId, SlotA1);

        Assert.True(result.IsSuccess);
        Assert.Null(result.Error);
        Assert.Null(result.VehicleError);
    }

    private sealed class FakeYardStore : IYardStore
    {
        public Dictionary<int, Vehicle> Vehicles { get; } = [];

        public HashSet<int> Slots { get; } = [];

        /// <summary>Existing history; the operations under test never change this list.</summary>
        public List<SlotAssignment> Assignments { get; } = [];

        public YardSaveOutcome NextOutcome { get; set; } = YardSaveOutcome.Saved;

        public int SaveCalls { get; private set; }

        public List<SlotAssignment> Parked { get; } = [];

        public Vehicle? ParkedVehicle { get; private set; }

        public List<(SlotAssignment Released, SlotAssignment Added)> Moved { get; } = [];

        public List<(Vehicle Vehicle, SlotAssignment? Released)> GatedOut { get; } = [];

        public Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Vehicles.GetValueOrDefault(vehicleId));

        public Task<bool> SlotExistsAsync(int yardSlotId, CancellationToken cancellationToken) =>
            Task.FromResult(Slots.Contains(yardSlotId));

        public Task<bool> IsSlotOccupiedAsync(int yardSlotId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.Any(a => a.YardSlotId == yardSlotId && a.IsCurrent));

        public Task<SlotAssignment?> FindCurrentAssignmentAsync(int vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Assignments.SingleOrDefault(a => a.VehicleId == vehicleId && a.IsCurrent));

        public Task<YardSaveOutcome> TryParkAsync(Vehicle vehicle, SlotAssignment added, CancellationToken cancellationToken)
        {
            SaveCalls++;
            if (NextOutcome == YardSaveOutcome.Saved)
            {
                ParkedVehicle = vehicle;
                Parked.Add(added);
            }

            return Task.FromResult(NextOutcome);
        }

        public Task<YardSaveOutcome> TryMoveAsync(SlotAssignment released, SlotAssignment added, CancellationToken cancellationToken)
        {
            SaveCalls++;
            if (NextOutcome == YardSaveOutcome.Saved)
            {
                Moved.Add((released, added));
            }

            return Task.FromResult(NextOutcome);
        }

        public Task<YardSaveOutcome> TryGateOutAsync(Vehicle vehicle, SlotAssignment? released, CancellationToken cancellationToken)
        {
            SaveCalls++;
            if (NextOutcome == YardSaveOutcome.Saved)
            {
                GatedOut.Add((vehicle, released));
            }

            return Task.FromResult(NextOutcome);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;

        public override DateTimeOffset GetUtcNow() => Now;
    }
}
