using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Tests.Vehicles;

public class VehicleTests
{
    private const string ValidNaVin = "1M8GDM9AXKP042788"; // check digit X
    private const string WrongCheckDigitVin = "1M8GDM9A1KP042788"; // position 9 changed
    private const int CustomerId = 1;
    private const int VoyageId = 2;

    private static readonly DateTimeOffset GateIn = new(2026, 12, 19, 10, 0, 0, TimeSpan.FromHours(1));

    private static VehicleResult CreateVehicle(
        string? vin = ValidNaVin,
        string? make = "Ford",
        string? model = "Mustang",
        Market market = Market.NorthAmerica,
        int customerId = CustomerId,
        int voyageId = VoyageId) =>
        Vehicle.Create(vin, make, model, market, customerId, voyageId, GateIn);

    private static Vehicle CreateValidVehicle()
    {
        var result = CreateVehicle();
        Assert.True(result.IsValid);
        return result.Vehicle;
    }

    [Fact]
    public void Create_ValidVehicle_SetsAllFields()
    {
        var result = CreateVehicle();

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Null(result.VinError);
        var vehicle = result.Vehicle;
        Assert.Equal(ValidNaVin, vehicle.Vin.Value);
        Assert.Equal("Ford", vehicle.Make);
        Assert.Equal("Mustang", vehicle.Model);
        Assert.Equal(Market.NorthAmerica, vehicle.Market);
        Assert.Equal(CustomerId, vehicle.CustomerId);
        Assert.Equal(VoyageId, vehicle.VoyageId);
        Assert.Equal(GateIn, vehicle.GateInAt);
        Assert.Null(vehicle.GateOutAt);
        Assert.True(vehicle.IsInTerminal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyMake_ReturnsMakeEmpty(string? make)
    {
        var result = CreateVehicle(make: make);

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.MakeEmpty, result.Error);
    }

    [Fact]
    public void Create_MakeAtMaxLength_IsValid()
    {
        var result = CreateVehicle(make: new string('M', Vehicle.MakeMaxLength));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_MakeOneOverMaxLength_ReturnsMakeTooLong()
    {
        var result = CreateVehicle(make: new string('M', Vehicle.MakeMaxLength + 1));

        Assert.Equal(VehicleError.MakeTooLong, result.Error);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyModel_ReturnsModelEmpty(string? model)
    {
        var result = CreateVehicle(model: model);

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.ModelEmpty, result.Error);
    }

    [Fact]
    public void Create_ModelAtMaxLength_IsValid()
    {
        var result = CreateVehicle(model: new string('M', Vehicle.ModelMaxLength));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_ModelOneOverMaxLength_ReturnsModelTooLong()
    {
        var result = CreateVehicle(model: new string('M', Vehicle.ModelMaxLength + 1));

        Assert.Equal(VehicleError.ModelTooLong, result.Error);
    }

    [Fact]
    public void Create_MakeAndModel_AreTrimmed()
    {
        var result = CreateVehicle(make: "  Ford  ", model: "\tMustang ");

        Assert.True(result.IsValid);
        Assert.Equal("Ford", result.Vehicle.Make);
        Assert.Equal("Mustang", result.Vehicle.Model);
    }

    [Fact]
    public void Create_MakeAtMaxLengthWithSurroundingSpaces_IsValid()
    {
        var result = CreateVehicle(make: "  " + new string('M', Vehicle.MakeMaxLength) + "  ");

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_NorthAmerica_WrongCheckDigit_ReturnsInvalidVin()
    {
        var result = CreateVehicle(vin: WrongCheckDigitVin, market: Market.NorthAmerica);

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.InvalidVin, result.Error);
        Assert.Equal(VinError.CheckDigitMismatch, result.VinError);
    }

    [Fact]
    public void Create_OtherMarket_SameWrongCheckDigitVin_IsValid()
    {
        var result = CreateVehicle(vin: WrongCheckDigitVin, market: Market.Other);

        Assert.True(result.IsValid);
        Assert.Equal(WrongCheckDigitVin, result.Vehicle.Vin.Value);
        Assert.Equal(Market.Other, result.Vehicle.Market);
    }

    [Fact]
    public void Create_OtherMarket_ForbiddenLetter_ReturnsInvalidVin()
    {
        var result = CreateVehicle(vin: "1M8GDM9AXKP04278O", market: Market.Other);

        Assert.Equal(VehicleError.InvalidVin, result.Error);
        Assert.Equal(VinError.ForbiddenLetter, result.VinError);
    }

    [Fact]
    public void Create_InvalidVinAndEmptyMakeAndModel_ReportsInvalidVinFirst()
    {
        var result = CreateVehicle(vin: "", make: "", model: "");

        Assert.Equal(VehicleError.InvalidVin, result.Error);
        Assert.Equal(VinError.Empty, result.VinError);
    }

    [Fact]
    public void Create_EmptyMakeAndEmptyModel_ReportsMakeEmptyFirst()
    {
        var result = CreateVehicle(make: "", model: "");

        Assert.Equal(VehicleError.MakeEmpty, result.Error);
        Assert.Null(result.VinError);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_CustomerNotChosen_ReturnsCustomerRequired(int customerId)
    {
        var result = CreateVehicle(customerId: customerId);

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.CustomerRequired, result.Error);
    }

    [Fact]
    public void Create_CustomerIdOne_IsValid()
    {
        var result = CreateVehicle(customerId: 1);

        Assert.True(result.IsValid);
        Assert.Equal(1, result.Vehicle.CustomerId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void Create_VoyageNotChosen_ReturnsVoyageRequired(int voyageId)
    {
        var result = CreateVehicle(voyageId: voyageId);

        Assert.False(result.IsValid);
        Assert.Equal(VehicleError.VoyageRequired, result.Error);
    }

    [Fact]
    public void Create_VoyageIdOne_IsValid()
    {
        var result = CreateVehicle(voyageId: 1);

        Assert.True(result.IsValid);
        Assert.Equal(1, result.Vehicle.VoyageId);
    }

    [Fact]
    public void Create_EmptyModelAndNoCustomer_ReportsModelEmptyFirst()
    {
        var result = CreateVehicle(model: "", customerId: 0);

        Assert.Equal(VehicleError.ModelEmpty, result.Error);
    }

    [Fact]
    public void Create_NoCustomerAndNoVoyage_ReportsCustomerRequiredFirst()
    {
        var result = CreateVehicle(customerId: 0, voyageId: 0);

        Assert.Equal(VehicleError.CustomerRequired, result.Error);
    }

    [Fact]
    public void IsInTerminal_AfterGateOut_IsFalse()
    {
        var vehicle = CreateValidVehicle();
        var gateOut = GateIn.AddDays(3);

        var error = vehicle.GateOut(gateOut);

        Assert.Null(error);
        Assert.Equal(gateOut, vehicle.GateOutAt);
        Assert.False(vehicle.IsInTerminal);
    }

    [Fact]
    public void GateOut_SameMomentAsGateIn_IsAccepted()
    {
        var vehicle = CreateValidVehicle();

        var error = vehicle.GateOut(GateIn);

        Assert.Null(error);
        Assert.False(vehicle.IsInTerminal);
    }

    [Fact]
    public void GateOut_OneTickBeforeGateIn_IsRejected()
    {
        var vehicle = CreateValidVehicle();

        var error = vehicle.GateOut(GateIn.AddTicks(-1));

        Assert.Equal(VehicleError.GateOutBeforeGateIn, error);
        Assert.Null(vehicle.GateOutAt);
        Assert.True(vehicle.IsInTerminal);
    }

    [Fact]
    public void GateOut_ComparesInstants_NotWallClock()
    {
        // Gate-in 10:00 at +01:00 is 09:00 UTC. 09:30 UTC is later, even though "09:30" < "10:00".
        var vehicle = CreateValidVehicle();
        var gateOutUtc = new DateTimeOffset(2026, 12, 19, 9, 30, 0, TimeSpan.Zero);

        var error = vehicle.GateOut(gateOutUtc);

        Assert.Null(error);
    }

    [Fact]
    public void GateOut_Twice_IsRejectedAndKeepsFirstTime()
    {
        var vehicle = CreateValidVehicle();
        var first = GateIn.AddDays(1);
        Assert.Null(vehicle.GateOut(first));

        var error = vehicle.GateOut(GateIn.AddDays(2));

        Assert.Equal(VehicleError.AlreadyGatedOut, error);
        Assert.Equal(first, vehicle.GateOutAt);
    }
}
