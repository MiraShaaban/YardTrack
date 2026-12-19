using YardTrack.Domain.Inspections;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Tests.Inspections;

public class InspectionRecorderTests
{
    private const int VehicleId = 7;
    private const int MissingId = 999;

    private static readonly DateTimeOffset GateIn = new(2026, 12, 19, 8, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset Now = new(2026, 12, 19, 22, 30, 0, TimeSpan.Zero);

    private static readonly DamageLineInput[] OneScratch = [new("01", "01", 2, null)];

    private readonly FakeInspectionStore _store = new();
    private readonly InspectionRecorder _recorder;

    public InspectionRecorderTests()
    {
        var created = Vehicle.Create("1M8GDM9AXKP042788", "Ford", "Mustang", Market.Other, customerId: 1, voyageId: 2, GateIn);
        Assert.True(created.IsValid);
        _store.Vehicles[VehicleId] = created.Vehicle;
        _recorder = new InspectionRecorder(_store, new FixedTimeProvider(Now));
    }

    [Fact]
    public async Task Record_Valid_SavesInspectionAtClockNowInUtc()
    {
        var result = await _recorder.RecordAsync(VehicleId, InspectionType.Discharge, "Rami", OneScratch);

        Assert.True(result.IsValid);
        var (vehicle, saved) = Assert.Single(_store.Added);
        Assert.Same(_store.Vehicles[VehicleId], vehicle);
        Assert.Same(result.Inspection, saved);
        Assert.Equal(VehicleId, saved.VehicleId);
        Assert.Equal(InspectionType.Discharge, saved.Type);
        Assert.Equal(Now, saved.InspectedAt);
        Assert.Equal(TimeSpan.Zero, saved.InspectedAt.Offset);
        Assert.Single(saved.DamageLines);
    }

    [Fact]
    public async Task Record_NoDamageLines_IsSaved()
    {
        var result = await _recorder.RecordAsync(VehicleId, InspectionType.GateOut, "Rami", []);

        Assert.True(result.IsValid);
        Assert.Empty(Assert.Single(_store.Added).Inspection.DamageLines);
    }

    [Fact]
    public async Task Record_UnknownVehicle_ReturnsVehicleNotFound()
    {
        var result = await _recorder.RecordAsync(MissingId, InspectionType.Discharge, "Rami", OneScratch);

        Assert.Equal(InspectionError.VehicleNotFound, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Record_GatedOutVehicle_ReturnsVehicleNotInTerminal()
    {
        Assert.Null(_store.Vehicles[VehicleId].GateOut(GateIn.AddHours(1)));

        var result = await _recorder.RecordAsync(VehicleId, InspectionType.GateOut, "Rami", OneScratch);

        Assert.Equal(InspectionError.VehicleNotInTerminal, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Record_GatedOutVehicleAndInvalidInput_ReportsVehicleFirst()
    {
        Assert.Null(_store.Vehicles[VehicleId].GateOut(GateIn.AddHours(1)));

        var result = await _recorder.RecordAsync(VehicleId, InspectionType.GateOut, inspector: null, [new("99", "99", 0, null)]);

        Assert.Equal(InspectionError.VehicleNotInTerminal, result.Error);
    }

    [Fact]
    public async Task Record_InvalidInput_ReturnsErrorAndSavesNothing()
    {
        var result = await _recorder.RecordAsync(VehicleId, InspectionType.Discharge, "Rami", [new("01", "01", 7, null)]);

        Assert.Equal(InspectionError.SeverityOutOfRange, result.Error);
        Assert.Equal(1, result.LineNumber);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Record_NoInspector_ReturnsInspectorRequiredAndSavesNothing()
    {
        var result = await _recorder.RecordAsync(VehicleId, InspectionType.Discharge, "  ", OneScratch);

        Assert.Equal(InspectionError.InspectorRequired, result.Error);
        Assert.Equal(0, _store.SaveCalls);
    }

    [Fact]
    public async Task Record_VehicleGatedOutByAnotherUserAtTheSameMoment_ReturnsChangedByAnotherUser()
    {
        _store.NextSaveSucceeds = false;

        var result = await _recorder.RecordAsync(VehicleId, InspectionType.GateOut, "Rami", OneScratch);

        Assert.False(result.IsValid);
        Assert.Equal(InspectionError.ChangedByAnotherUser, result.Error);
        Assert.Null(result.Inspection);
        Assert.Equal(1, _store.SaveCalls);
        Assert.Empty(_store.Added);
    }

    private sealed class FakeInspectionStore : IInspectionStore
    {
        public Dictionary<int, Vehicle> Vehicles { get; } = [];

        public bool NextSaveSucceeds { get; set; } = true;

        public int SaveCalls { get; private set; }

        public List<(Vehicle Vehicle, Inspection Inspection)> Added { get; } = [];

        public Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken) =>
            Task.FromResult(Vehicles.GetValueOrDefault(vehicleId));

        public Task<bool> TryAddAsync(Vehicle vehicle, Inspection inspection, CancellationToken cancellationToken)
        {
            SaveCalls++;
            if (NextSaveSucceeds)
            {
                Added.Add((vehicle, inspection));
            }

            return Task.FromResult(NextSaveSucceeds);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
