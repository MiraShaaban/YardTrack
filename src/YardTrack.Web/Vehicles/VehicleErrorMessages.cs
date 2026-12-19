using YardTrack.Domain.Vehicles;

namespace YardTrack.Web.Vehicles;

/// <summary>
/// Human messages for <see cref="VehicleError"/> and <see cref="VinError"/>.
/// Every enum value has a message; a new value without one throws, so it is noticed at once.
/// </summary>
public static class VehicleErrorMessages
{
    /// <param name="result">A failed result.</param>
    /// <param name="vin">The VIN as typed, used in the "already in terminal" message.</param>
    public static string For(VehicleResult result, string? vin)
    {
        if (result.IsValid)
        {
            throw new ArgumentException("The result is valid; there is no error to show.", nameof(result));
        }

        return result.Error.Value == VehicleError.InvalidVin && result.VinError is { } vinError
            ? For(vinError)
            : For(result.Error.Value, vin);
    }

    public static string For(VinError error) => error switch
    {
        VinError.Empty => "Enter a VIN.",
        VinError.WrongLength => "VIN must be exactly 17 characters.",
        VinError.InvalidCharacter => "VIN can contain only letters A–Z and digits 0–9 (no spaces, dashes or other symbols).",
        VinError.ForbiddenLetter => "VIN cannot contain the letters I, O or Q (they look like 1 and 0). Check for a typing mistake.",
        VinError.CheckDigitMismatch => "The VIN check digit (9th character) does not match. Check the VIN for a typing mistake. North America vehicles need a valid check digit.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "No message for this VIN error."),
    };

    public static string For(VehicleError error, string? vin) => error switch
    {
        VehicleError.InvalidVin => "The VIN is not valid.",
        VehicleError.MakeEmpty => "Enter the make.",
        VehicleError.MakeTooLong => $"Make can be at most {Vehicle.MakeMaxLength} characters.",
        VehicleError.ModelEmpty => "Enter the model.",
        VehicleError.ModelTooLong => $"Model can be at most {Vehicle.ModelMaxLength} characters.",
        VehicleError.CustomerRequired => "Choose a customer.",
        VehicleError.VoyageRequired => "Choose a voyage.",
        VehicleError.AlreadyInTerminal => $"A vehicle with VIN {Normalise(vin)} is already in the terminal.",
        VehicleError.GateOutBeforeGateIn => "Gate-out time cannot be before the gate-in time.",
        VehicleError.AlreadyGatedOut => "This vehicle has already gated out.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "No message for this vehicle error."),
    };

    private static string Normalise(string? vin) => (vin ?? "").Trim().ToUpperInvariant();
}
