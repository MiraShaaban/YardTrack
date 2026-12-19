namespace YardTrack.Domain.Inspections;

/// <summary>What the comparison could do.</summary>
public enum ComparisonOutcome
{
    /// <summary>No gate-out inspection yet: nothing to compare. <see cref="DamageComparisonResult.Lines"/> is empty.</summary>
    NoGateOutInspection,

    /// <summary>
    /// A gate-out inspection but no discharge inspection: it cannot tell what happened in the terminal.
    /// Every gate-out line is <see cref="DamageChange.CannotTell"/>; none is New or Worse.
    /// </summary>
    NoDischargeInspection,

    /// <summary>Both inspections exist and were compared.</summary>
    Compared,
}

/// <summary>Result of one area + type in the comparison.</summary>
public enum DamageChange
{
    /// <summary>At gate-out, not at discharge: happened in the terminal.</summary>
    New,

    /// <summary>At both, gate-out severity the same or lower than at discharge.</summary>
    Unchanged,

    /// <summary>At both, higher severity at gate-out: also happened in the terminal.</summary>
    Worse,

    /// <summary>At discharge, missing at gate-out: shown for review, never counted as terminal damage.</summary>
    NotFoundAtGateOut,

    /// <summary>At gate-out, but there is no discharge inspection to compare with. Never counted as terminal damage.</summary>
    CannotTell,
}

/// <summary>One area + type in the comparison. A severity is null when that inspection did not have the line.</summary>
public sealed record DamageComparisonLine(
    string AreaCode,
    string TypeCode,
    int? DischargeSeverity,
    int? GateOutSeverity,
    DamageChange Change)
{
    /// <summary>Damage that happened while the vehicle was in the terminal.</summary>
    public bool IsTerminalDamage => Change is DamageChange.New or DamageChange.Worse;
}

/// <summary>The outcome of <see cref="DamageComparison.Compare"/>.</summary>
public sealed class DamageComparisonResult
{
    internal DamageComparisonResult(
        ComparisonOutcome outcome,
        Inspection? discharge,
        Inspection? gateOut,
        IReadOnlyList<DamageComparisonLine> lines)
    {
        Outcome = outcome;
        Discharge = discharge;
        GateOut = gateOut;
        Lines = lines;
    }

    public ComparisonOutcome Outcome { get; }

    /// <summary>The latest discharge inspection, used for the comparison; null if there is none.</summary>
    public Inspection? Discharge { get; }

    /// <summary>The latest gate-out inspection, used for the comparison; null if there is none.</summary>
    public Inspection? GateOut { get; }

    /// <summary>Ordered by area code, then type code.</summary>
    public IReadOnlyList<DamageComparisonLine> Lines { get; }

    /// <summary>Lines that are New or Worse.</summary>
    public int TerminalDamageCount => Lines.Count(l => l.IsTerminalDamage);
}

/// <summary>
/// Compares the latest discharge inspection with the latest gate-out inspection of one vehicle visit,
/// matching damage lines by area + type. Pure: no storage, no clock.
/// </summary>
public static class DamageComparison
{
    /// <param name="inspections">All inspections of ONE vehicle visit, in any order.</param>
    /// <exception cref="ArgumentException">The inspections belong to more than one vehicle.</exception>
    public static DamageComparisonResult Compare(IEnumerable<Inspection> inspections)
    {
        ArgumentNullException.ThrowIfNull(inspections);

        var all = inspections.ToList();
        if (all.Select(i => i.VehicleId).Distinct().Count() > 1)
        {
            throw new ArgumentException("All inspections must belong to the same vehicle visit.", nameof(inspections));
        }

        var discharge = Latest(all, InspectionType.Discharge);
        var gateOut = Latest(all, InspectionType.GateOut);

        if (gateOut is null)
        {
            return new DamageComparisonResult(ComparisonOutcome.NoGateOutInspection, discharge, null, []);
        }

        if (discharge is null)
        {
            var cannotTell = Ordered(gateOut.DamageLines)
                .Select(l => new DamageComparisonLine(l.AreaCode, l.TypeCode, null, l.Severity, DamageChange.CannotTell))
                .ToList();
            return new DamageComparisonResult(ComparisonOutcome.NoDischargeInspection, null, gateOut, cannotTell);
        }

        var atDischarge = discharge.DamageLines.ToDictionary(l => (l.AreaCode, l.TypeCode));
        var atGateOut = gateOut.DamageLines.ToDictionary(l => (l.AreaCode, l.TypeCode));

        var lines = atDischarge.Keys
            .Union(atGateOut.Keys)
            .OrderBy(k => k.AreaCode, StringComparer.Ordinal)
            .ThenBy(k => k.TypeCode, StringComparer.Ordinal)
            .Select(key =>
            {
                var before = atDischarge.GetValueOrDefault(key)?.Severity;
                var after = atGateOut.GetValueOrDefault(key)?.Severity;
                return new DamageComparisonLine(key.AreaCode, key.TypeCode, before, after, Classify(before, after));
            })
            .ToList();

        return new DamageComparisonResult(ComparisonOutcome.Compared, discharge, gateOut, lines);
    }

    private static DamageChange Classify(int? discharge, int? gateOut) => (discharge, gateOut) switch
    {
        (null, not null) => DamageChange.New,
        (not null, null) => DamageChange.NotFoundAtGateOut,
        (int d, int g) when g > d => DamageChange.Worse,
        (not null, not null) => DamageChange.Unchanged, // same or lower severity at gate-out
        _ => throw new InvalidOperationException("A comparison line must come from at least one inspection."),
    };

    /// <summary>Latest by inspection time; the higher id wins a tie.</summary>
    private static Inspection? Latest(IEnumerable<Inspection> inspections, InspectionType type) =>
        inspections
            .Where(i => i.Type == type)
            .OrderByDescending(i => i.InspectedAt)
            .ThenByDescending(i => i.Id)
            .FirstOrDefault();

    private static IEnumerable<DamageLine> Ordered(IEnumerable<DamageLine> lines) =>
        lines.OrderBy(l => l.AreaCode, StringComparer.Ordinal).ThenBy(l => l.TypeCode, StringComparer.Ordinal);
}
