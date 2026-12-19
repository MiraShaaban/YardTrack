namespace YardTrack.Domain.Inspections;

/// <summary>
/// Area and type codes for damage lines, in the style of the AIAG / ECG damage codes
/// (2-digit area + 2-digit type + severity).
/// <para>
/// ILLUSTRATIVE ONLY: this is a small made-up list for YardTrack, NOT the official AIAG or ECG
/// code list. The codes and names here do not match the real standard.
/// </para>
/// </summary>
public static class DamageCodes
{
    /// <summary>Where on the vehicle. Code (2 digits) → name.</summary>
    public static IReadOnlyDictionary<string, string> Areas { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["01"] = "Front bumper",
        ["02"] = "Hood",
        ["03"] = "Roof",
        ["04"] = "Trunk / tailgate",
        ["05"] = "Rear bumper",
        ["06"] = "Front door left",
        ["07"] = "Front door right",
        ["08"] = "Windshield",
        ["09"] = "Wheel / tyre",
        ["10"] = "Mirror",
    };

    /// <summary>What kind of damage. Code (2 digits) → name.</summary>
    public static IReadOnlyDictionary<string, string> Types { get; } = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["01"] = "Scratch",
        ["02"] = "Dent",
        ["03"] = "Chip",
        ["04"] = "Crack",
        ["05"] = "Broken",
        ["06"] = "Missing",
        ["07"] = "Paint damage",
        ["08"] = "Stain / soiling",
    };

    public static bool IsKnownArea(string? code) => code is not null && Areas.ContainsKey(code);

    public static bool IsKnownType(string? code) => code is not null && Types.ContainsKey(code);
}
