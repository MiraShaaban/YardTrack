using YardTrack.Domain.Inspections;

namespace YardTrack.Web.Inspections;

/// <summary>Display names for inspection enums and damage codes.</summary>
public static class InspectionNames
{
    public static string For(InspectionType type) => type switch
    {
        InspectionType.Discharge => "Discharge",
        InspectionType.GateOut => "Gate-out",
        _ => throw new ArgumentOutOfRangeException(nameof(type), type, "No display name for this inspection type."),
    };

    public static string For(DamageChange change) => change switch
    {
        DamageChange.New => "New",
        DamageChange.Unchanged => "Unchanged",
        DamageChange.Worse => "Worse",
        DamageChange.NotFoundAtGateOut => "Not found at gate-out (review)",
        DamageChange.CannotTell => "Cannot tell",
        _ => throw new ArgumentOutOfRangeException(nameof(change), change, "No display name for this damage change."),
    };

    /// <summary>For example "02 Hood". An unknown code (should not happen) is shown as is.</summary>
    public static string Area(string code) =>
        DamageCodes.Areas.TryGetValue(code, out var name) ? $"{code} {name}" : code;

    /// <summary>For example "01 Scratch". An unknown code (should not happen) is shown as is.</summary>
    public static string Type(string code) =>
        DamageCodes.Types.TryGetValue(code, out var name) ? $"{code} {name}" : code;
}
