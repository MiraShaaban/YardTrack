using YardTrack.Domain.Vehicles;

namespace YardTrack.Infrastructure.Configurations;

/// <summary>Turns a stored VIN string back into a <see cref="Vin"/>.</summary>
internal static class VinConverter
{
    /// <summary>
    /// The check digit was validated when the vehicle was created (it depends on the market,
    /// which is a separate column), so only the format is re-checked here. Corrupt data fails loudly.
    /// </summary>
    public static Vin FromDatabase(string value)
    {
        var result = Vin.Create(value, requireCheckDigit: false);
        if (!result.IsValid)
        {
            throw new InvalidOperationException(
                $"Stored VIN '{value}' is not a valid VIN ({result.Error}).");
        }

        return result.Vin;
    }
}
