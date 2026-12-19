using YardTrack.Domain.Yard;
using YardTrack.Web.Vehicles;

namespace YardTrack.Web.Yard;

/// <summary>
/// Human messages for <see cref="YardError"/>. Every enum value has a message; a new value
/// without one throws, so it is noticed at once.
/// </summary>
public static class YardErrorMessages
{
    /// <param name="result">A failed result.</param>
    public static string For(YardResult result)
    {
        if (result.IsSuccess)
        {
            throw new ArgumentException("The result is a success; there is no error to show.", nameof(result));
        }

        return result.Error.Value == YardError.GateOutRejected && result.VehicleError is { } vehicleError
            ? VehicleErrorMessages.For(vehicleError, vin: null)
            : For(result.Error.Value);
    }

    public static string For(YardError error) => error switch
    {
        YardError.VehicleNotFound => "This vehicle was not found. Refresh the page.",
        YardError.VehicleNotInTerminal => "This vehicle has already gated out.",
        YardError.AlreadyParked => "This vehicle is already parked in a slot. Use Move instead.",
        YardError.NotParked => "This vehicle is not parked in any slot.",
        YardError.SlotNotFound => "This slot was not found. Refresh the page.",
        YardError.SameSlot => "The vehicle is already in this slot. Choose a different slot.",
        YardError.SlotOccupied => "This slot is already taken by another vehicle. Choose another slot.",
        YardError.GateOutRejected => "The gate-out was rejected.",
        YardError.ChangedByAnotherUser => "Someone else changed this vehicle a moment ago. Refresh and try again.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "No message for this yard error."),
    };
}
