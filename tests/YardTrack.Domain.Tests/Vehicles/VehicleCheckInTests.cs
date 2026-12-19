using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Tests.Vehicles;

public class VehicleCheckInTests
{
    private const string ValidNaVin = "1M8GDM9AXKP042788";
    private const string WrongCheckDigitVin = "1M8GDM9A1KP042788";

    private static readonly DateTimeOffset Now = new(2026, 12, 19, 22, 30, 0, TimeSpan.Zero);

    private readonly FakeVehicleCheckInStore _store = new();
    private readonly VehicleCheckIn _checkIn;

    public VehicleCheckInTests()
    {
        _checkIn = new VehicleCheckIn(_store, new FixedTimeProvider(Now));
    }

    private Task<VehicleResult> CheckIn(
        string? vin = ValidNaVin,
        string? make = "Ford",
        Market market = Market.NorthAmerica) =>
        _checkIn.CheckInAsync(vin, make, "Mustang", market, customerId: 1, voyageId: 2);

    [Fact]
    public async Task CheckIn_Valid_SavesVehicleOnce()
    {
        var result = await CheckIn();

        Assert.True(result.IsValid);
        var saved = Assert.Single(_store.Added);
        Assert.Same(result.Vehicle, saved);
        Assert.Equal(ValidNaVin, saved.Vin.Value);
    }

    [Fact]
    public async Task CheckIn_Valid_GateInIsClockNowInUtc()
    {
        var result = await CheckIn();

        Assert.True(result.IsValid);
        Assert.Equal(Now, result.Vehicle.GateInAt);
        Assert.Equal(TimeSpan.Zero, result.Vehicle.GateInAt.Offset);
    }

    [Fact]
    public async Task CheckIn_InvalidVin_ReturnsVinErrorAndTouchesNoStore()
    {
        var result = await CheckIn(vin: WrongCheckDigitVin, market: Market.NorthAmerica);

        Assert.Equal(VehicleError.InvalidVin, result.Error);
        Assert.Equal(VinError.CheckDigitMismatch, result.VinError);
        Assert.Equal(0, _store.IsInTerminalCalls);
        Assert.Empty(_store.Added);
    }

    [Fact]
    public async Task CheckIn_EmptyMake_ReturnsMakeEmptyAndTouchesNoStore()
    {
        var result = await CheckIn(make: " ");

        Assert.Equal(VehicleError.MakeEmpty, result.Error);
        Assert.Equal(0, _store.IsInTerminalCalls);
        Assert.Empty(_store.Added);
    }

    [Fact]
    public async Task CheckIn_VinAlreadyInTerminal_ReturnsAlreadyInTerminalAndSavesNothing()
    {
        _store.InTerminal.Add(ValidNaVin);

        var result = await CheckIn();

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.AlreadyInTerminal, result.Error);
        Assert.Null(result.VinError);
        Assert.Empty(_store.Added);
    }

    [Fact]
    public async Task CheckIn_LowercaseAndPaddedVinAlreadyInTerminal_IsDetected()
    {
        _store.InTerminal.Add(ValidNaVin);

        var result = await CheckIn(vin: "  1m8gdm9axkp042788 ");

        Assert.Equal(VehicleError.AlreadyInTerminal, result.Error);
        Assert.Empty(_store.Added);
    }

    [Fact]
    public async Task CheckIn_OtherVinInTerminal_IsAccepted()
    {
        _store.InTerminal.Add(WrongCheckDigitVin);

        var result = await CheckIn();

        Assert.True(result.IsValid);
        Assert.Single(_store.Added);
    }

    [Fact]
    public async Task CheckIn_SavedByAnotherUserAtTheSameMoment_ReturnsAlreadyInTerminal()
    {
        // The check before saving passes, but the database rejects the save (unique index).
        _store.RejectAdd = true;

        var result = await CheckIn();

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.AlreadyInTerminal, result.Error);
        Assert.Equal(1, _store.IsInTerminalCalls);
        Assert.Empty(_store.Added);
    }

    private sealed class FakeVehicleCheckInStore : IVehicleCheckInStore
    {
        public HashSet<string> InTerminal { get; } = [];

        public List<Vehicle> Added { get; } = [];

        public bool RejectAdd { get; set; }

        public int IsInTerminalCalls { get; private set; }

        public Task<bool> IsInTerminalAsync(Vin vin, CancellationToken cancellationToken)
        {
            IsInTerminalCalls++;
            return Task.FromResult(InTerminal.Contains(vin.Value));
        }

        public Task<bool> TryAddAsync(Vehicle vehicle, CancellationToken cancellationToken)
        {
            if (RejectAdd)
            {
                return Task.FromResult(false);
            }

            Added.Add(vehicle);
            return Task.FromResult(true);
        }
    }

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
