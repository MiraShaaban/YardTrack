namespace YardTrack.Domain.Vehicles;

/// <summary>Why a VIN was rejected. When several rules fail, the first one in this order is reported.</summary>
public enum VinError
{
    /// <summary>Input was null, empty or only whitespace.</summary>
    Empty,

    /// <summary>Not exactly 17 characters after trimming.</summary>
    WrongLength,

    /// <summary>Contains a character other than A–Z or 0–9.</summary>
    InvalidCharacter,

    /// <summary>Contains I, O or Q.</summary>
    ForbiddenLetter,

    /// <summary>Check digit (position 9) does not match the calculated value.</summary>
    CheckDigitMismatch,
}
