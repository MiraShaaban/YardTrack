namespace YardTrack.Domain.Vehicles;

/// <summary>
/// One visit of a vehicle to the terminal, from gate-in to gate-out.
/// The only way to get a new one is <see cref="Create"/>.
/// </summary>
public class Vehicle
{
    public const int MakeMaxLength = 50;
    public const int ModelMaxLength = 100;

    // For EF Core only.
    private Vehicle()
    {
        Vin = null!;
        Make = null!;
        Model = null!;
    }

    private Vehicle(Vin vin, string make, string model, Market market, int customerId, int voyageId, DateTimeOffset gateInAt)
    {
        Vin = vin;
        Make = make;
        Model = model;
        Market = market;
        CustomerId = customerId;
        VoyageId = voyageId;
        GateInAt = gateInAt;
    }

    public int Id { get; private set; }

    public Vin Vin { get; private set; }

    public string Make { get; private set; }

    public string Model { get; private set; }

    public Market Market { get; private set; }

    public int CustomerId { get; private set; }

    public int VoyageId { get; private set; }

    public DateTimeOffset GateInAt { get; private set; }

    /// <summary>Null while the vehicle is still in the terminal.</summary>
    public DateTimeOffset? GateOutAt { get; private set; }

    /// <summary>Gated in and not yet gated out.</summary>
    public bool IsInTerminal => GateOutAt is null;

    /// <summary>
    /// Validates and creates a vehicle at gate-in. The VIN check digit is required when
    /// <paramref name="market"/> is <see cref="Market.NorthAmerica"/>. Make and model are trimmed.
    /// Customer and voyage ids must be positive (zero means "not chosen").
    /// </summary>
    public static VehicleResult Create(
        string? vin,
        string? make,
        string? model,
        Market market,
        int customerId,
        int voyageId,
        DateTimeOffset gateInAt)
    {
        var vinResult = Vin.Create(vin, requireCheckDigit: market == Market.NorthAmerica);
        if (!vinResult.IsValid)
        {
            return VehicleResult.InvalidVin(vinResult.Error.Value);
        }

        if (string.IsNullOrWhiteSpace(make))
        {
            return VehicleResult.Failure(VehicleError.MakeEmpty);
        }

        var trimmedMake = make.Trim();
        if (trimmedMake.Length > MakeMaxLength)
        {
            return VehicleResult.Failure(VehicleError.MakeTooLong);
        }

        if (string.IsNullOrWhiteSpace(model))
        {
            return VehicleResult.Failure(VehicleError.ModelEmpty);
        }

        var trimmedModel = model.Trim();
        if (trimmedModel.Length > ModelMaxLength)
        {
            return VehicleResult.Failure(VehicleError.ModelTooLong);
        }

        if (customerId <= 0)
        {
            return VehicleResult.Failure(VehicleError.CustomerRequired);
        }

        if (voyageId <= 0)
        {
            return VehicleResult.Failure(VehicleError.VoyageRequired);
        }

        return VehicleResult.Success(
            new Vehicle(vinResult.Vin, trimmedMake, trimmedModel, market, customerId, voyageId, gateInAt));
    }

    /// <summary>
    /// Records the gate-out time. Returns null on success, otherwise the reason it was rejected.
    /// A gate-out time is never overwritten.
    /// </summary>
    public VehicleError? GateOut(DateTimeOffset at)
    {
        if (GateOutAt is not null)
        {
            return VehicleError.AlreadyGatedOut;
        }

        if (at < GateInAt)
        {
            return VehicleError.GateOutBeforeGateIn;
        }

        GateOutAt = at;
        return null;
    }
}
