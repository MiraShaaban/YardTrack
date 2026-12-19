using System.Diagnostics.CodeAnalysis;

namespace YardTrack.Domain.Vehicles;

/// <summary>Outcome of <see cref="Vin.Create"/>: either a valid <see cref="Vin"/> or the reason it was rejected.</summary>
public sealed class VinResult
{
    private VinResult(Vin? vin, VinError? error)
    {
        Vin = vin;
        Error = error;
    }

    [MemberNotNullWhen(true, nameof(Vin))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsValid => Vin is not null;

    public Vin? Vin { get; }

    public VinError? Error { get; }

    internal static VinResult Success(Vin vin) => new(vin, null);

    internal static VinResult Failure(VinError error) => new(null, error);
}
