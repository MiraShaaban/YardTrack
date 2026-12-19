using YardTrack.Domain.Inspections;

namespace YardTrack.Web.Inspections;

/// <summary>What the user entered on the inspections page. Validation happens in the Domain.</summary>
public sealed class InspectionForm
{
    /// <summary>Null until the user chooses; there is deliberately no default.</summary>
    public InspectionType? Type { get; set; }

    public string? Inspector { get; set; }

    /// <summary>No lines means "no damage".</summary>
    public List<DamageLineForm> Lines { get; } = [];

    public IReadOnlyList<DamageLineInput> ToInputs() =>
        Lines.Select(l => new DamageLineInput(l.AreaCode, l.TypeCode, l.Severity, l.Note)).ToList();
}

/// <summary>One damage line on the form.</summary>
public sealed class DamageLineForm
{
    /// <summary>"" = not chosen.</summary>
    public string AreaCode { get; set; } = "";

    /// <summary>"" = not chosen.</summary>
    public string TypeCode { get; set; } = "";

    /// <summary>0 = not chosen.</summary>
    public int Severity { get; set; }

    public string? Note { get; set; }
}
