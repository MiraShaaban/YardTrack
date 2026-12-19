namespace YardTrack.Domain.Vehicles;

/// <summary>
/// Vehicle Identification Number. Immutable; always 17 uppercase characters (A–Z, 0–9, never I, O, Q).
/// The only way to get one is <see cref="Create"/>.
/// </summary>
public sealed record Vin
{
    private const int Length = 17;
    private const int CheckDigitIndex = 8; // position 9

    private static readonly int[] Weights = [8, 7, 6, 5, 4, 3, 2, 10, 0, 9, 8, 7, 6, 5, 4, 3, 2];

    private Vin(string value)
    {
        Value = value;
    }

    public string Value { get; }

    /// <summary>
    /// Trims and uppercases <paramref name="input"/>, then validates it.
    /// </summary>
    /// <param name="input">Raw VIN as typed or received.</param>
    /// <param name="requireCheckDigit">True for the North American market: position 9 must match the check digit.</param>
    public static VinResult Create(string? input, bool requireCheckDigit)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return VinResult.Failure(VinError.Empty);
        }

        var value = input.Trim().ToUpperInvariant();

        if (value.Length != Length)
        {
            return VinResult.Failure(VinError.WrongLength);
        }

        foreach (var c in value)
        {
            if (!IsAsciiLetterOrDigit(c))
            {
                return VinResult.Failure(VinError.InvalidCharacter);
            }
        }

        foreach (var c in value)
        {
            if (c is 'I' or 'O' or 'Q')
            {
                return VinResult.Failure(VinError.ForbiddenLetter);
            }
        }

        if (requireCheckDigit && value[CheckDigitIndex] != CalculateCheckDigit(value))
        {
            return VinResult.Failure(VinError.CheckDigitMismatch);
        }

        return VinResult.Success(new Vin(value));
    }

    public override string ToString() => Value;

    private static bool IsAsciiLetterOrDigit(char c) =>
        c is (>= 'A' and <= 'Z') or (>= '0' and <= '9');

    /// <summary>Expects 17 valid, uppercase characters.</summary>
    private static char CalculateCheckDigit(string value)
    {
        var sum = 0;
        for (var i = 0; i < Length; i++)
        {
            sum += Transliterate(value[i]) * Weights[i];
        }

        var remainder = sum % 11;
        return remainder == 10 ? 'X' : (char)('0' + remainder);
    }

    private static int Transliterate(char c) => c switch
    {
        >= '0' and <= '9' => c - '0',
        'A' or 'J' => 1,
        'B' or 'K' or 'S' => 2,
        'C' or 'L' or 'T' => 3,
        'D' or 'M' or 'U' => 4,
        'E' or 'N' or 'V' => 5,
        'F' or 'W' => 6,
        'G' or 'P' or 'X' => 7,
        'H' or 'Y' => 8,
        'R' or 'Z' => 9,
        _ => throw new ArgumentOutOfRangeException(nameof(c), c, "Character has no VIN transliteration value."),
    };
}
