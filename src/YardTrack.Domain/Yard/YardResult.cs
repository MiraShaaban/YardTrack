using System.Diagnostics.CodeAnalysis;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Domain.Yard;

/// <summary>Outcome of a <see cref="YardOperations"/> call: success, or the reason it was rejected.</summary>
public sealed class YardResult
{
    private static readonly YardResult SuccessResult = new(null, null);

    private YardResult(YardError? error, VehicleError? vehicleError)
    {
        Error = error;
        VehicleError = vehicleError;
    }

    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsSuccess => Error is null;

    public YardError? Error { get; }

    /// <summary>Set only when <see cref="Error"/> is <see cref="YardError.GateOutRejected"/>.</summary>
    public VehicleError? VehicleError { get; }

    internal static YardResult Success() => SuccessResult;

    internal static YardResult Failure(YardError error) => new(error, null);

    internal static YardResult GateOutRejected(VehicleError vehicleError) => new(YardError.GateOutRejected, vehicleError);
}
