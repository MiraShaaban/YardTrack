using System.Diagnostics.CodeAnalysis;

namespace YardTrack.Domain.Vehicles;

/// <summary>Outcome of <see cref="Vehicle.Create"/>: either a valid <see cref="Vehicle"/> or the reason it was rejected.</summary>
public sealed class VehicleResult
{
    private VehicleResult(Vehicle? vehicle, VehicleError? error, VinError? vinError)
    {
        Vehicle = vehicle;
        Error = error;
        VinError = vinError;
    }

    [MemberNotNullWhen(true, nameof(Vehicle))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsValid => Vehicle is not null;

    public Vehicle? Vehicle { get; }

    public VehicleError? Error { get; }

    /// <summary>Set only when <see cref="Error"/> is <see cref="VehicleError.InvalidVin"/>.</summary>
    public VinError? VinError { get; }

    internal static VehicleResult Success(Vehicle vehicle) => new(vehicle, null, null);

    internal static VehicleResult Failure(VehicleError error) => new(null, error, null);

    internal static VehicleResult InvalidVin(VinError vinError) => new(null, VehicleError.InvalidVin, vinError);
}
