using YardTrack.Domain.Inspections;

namespace YardTrack.Domain.Tests.Inspections;

public class DamageComparisonTests
{
    private const int VehicleId = 7;

    // Codes from the illustrative list.
    private const string FrontBumper = "01";
    private const string Hood = "02";
    private const string RearBumper = "05";
    private const string Scratch = "01";
    private const string Dent = "02";

    private static readonly DateTimeOffset DischargeAt = new(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset GateOutAt = new(2026, 12, 10, 15, 0, 0, TimeSpan.Zero);

    private static Inspection Inspect(InspectionType type, DateTimeOffset at, params (string Area, string Type, int Severity)[] lines) =>
        InspectFor(VehicleId, type, at, lines);

    private static Inspection InspectFor(int vehicleId, InspectionType type, DateTimeOffset at, params (string Area, string Type, int Severity)[] lines)
    {
        var result = Inspection.Create(
            vehicleId,
            type,
            "Rami",
            lines.Select(l => new DamageLineInput(l.Area, l.Type, l.Severity, null)).ToList(),
            at);
        Assert.True(result.IsValid);
        return result.Inspection;
    }

    private static Inspection Discharge(params (string, string, int)[] lines) => Inspect(InspectionType.Discharge, DischargeAt, lines);

    private static Inspection GateOut(params (string, string, int)[] lines) => Inspect(InspectionType.GateOut, GateOutAt, lines);

    // ---------- Required cases ----------

    [Fact]
    public void NoDamageBothTimes_ComparedWithNoLines()
    {
        var discharge = Discharge();
        var gateOut = GateOut();

        var result = DamageComparison.Compare([discharge, gateOut]);

        Assert.Equal(ComparisonOutcome.Compared, result.Outcome);
        Assert.Same(discharge, result.Discharge);
        Assert.Same(gateOut, result.GateOut);
        Assert.Empty(result.Lines);
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void SameDamageBothTimes_IsUnchangedAndNotTerminalDamage()
    {
        var result = DamageComparison.Compare([
            Discharge((Hood, Dent, 3)),
            GateOut((Hood, Dent, 3)),
        ]);

        Assert.Equal(ComparisonOutcome.Compared, result.Outcome);
        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(Hood, Dent, 3, 3, DamageChange.Unchanged), line);
        Assert.False(line.IsTerminalDamage);
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void NewDamage_AtGateOutNotAtDischarge_IsNewAndTerminalDamage()
    {
        var result = DamageComparison.Compare([
            Discharge(),
            GateOut((RearBumper, Scratch, 2)),
        ]);

        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(RearBumper, Scratch, null, 2, DamageChange.New), line);
        Assert.True(line.IsTerminalDamage);
        Assert.Equal(1, result.TerminalDamageCount);
    }

    [Fact]
    public void NewDamage_SameAreaDifferentType_IsNew()
    {
        // Matching is by area AND type: a dent on a scratched hood is new damage.
        var result = DamageComparison.Compare([
            Discharge((Hood, Scratch, 2)),
            GateOut((Hood, Scratch, 2), (Hood, Dent, 2)),
        ]);

        Assert.Equal(DamageChange.Unchanged, result.Lines.Single(l => l.TypeCode == Scratch).Change);
        Assert.Equal(DamageChange.New, result.Lines.Single(l => l.TypeCode == Dent).Change);
        Assert.Equal(1, result.TerminalDamageCount);
    }

    [Fact]
    public void WorseDamage_OneLevelHigherAtGateOut_IsWorseAndTerminalDamage()
    {
        var result = DamageComparison.Compare([
            Discharge((Hood, Dent, 3)),
            GateOut((Hood, Dent, 4)),
        ]);

        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(Hood, Dent, 3, 4, DamageChange.Worse), line);
        Assert.True(line.IsTerminalDamage);
        Assert.Equal(1, result.TerminalDamageCount);
    }

    [Fact]
    public void DamageNotFoundAtGateOut_IsShownForReviewAndNotTerminalDamage()
    {
        var result = DamageComparison.Compare([
            Discharge((FrontBumper, Scratch, 2)),
            GateOut(),
        ]);

        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(FrontBumper, Scratch, 2, null, DamageChange.NotFoundAtGateOut), line);
        Assert.False(line.IsTerminalDamage);
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void NoDischargeInspection_CannotTell_EveryGateOutLineIsCannotTellAndNoneIsNew()
    {
        var gateOut = GateOut((Hood, Dent, 3), (FrontBumper, Scratch, 1));

        var result = DamageComparison.Compare([gateOut]);

        Assert.Equal(ComparisonOutcome.NoDischargeInspection, result.Outcome);
        Assert.Null(result.Discharge);
        Assert.Same(gateOut, result.GateOut);
        Assert.Equal(
            [
                new DamageComparisonLine(FrontBumper, Scratch, null, 1, DamageChange.CannotTell),
                new DamageComparisonLine(Hood, Dent, null, 3, DamageChange.CannotTell),
            ],
            result.Lines);
        Assert.DoesNotContain(result.Lines, l => l.Change is DamageChange.New or DamageChange.Worse);
        Assert.All(result.Lines, l => Assert.False(l.IsTerminalDamage));
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void NoDischargeInspection_GateOutWithNoDamage_CannotTellWithNoLines()
    {
        var result = DamageComparison.Compare([GateOut()]);

        Assert.Equal(ComparisonOutcome.NoDischargeInspection, result.Outcome);
        Assert.Empty(result.Lines);
    }

    [Fact]
    public void Correction_LatestInspectionOfEachTypeWins()
    {
        // Discharge first recorded with a hood dent of 2, corrected to 4 an hour later.
        // Gate-out first recorded with a new rear scratch, corrected to no damage there but the dent at 4.
        var dischargeFirst = Inspect(InspectionType.Discharge, DischargeAt, (Hood, Dent, 2));
        var dischargeCorrection = Inspect(InspectionType.Discharge, DischargeAt.AddHours(1), (Hood, Dent, 4));
        var gateOutFirst = Inspect(InspectionType.GateOut, GateOutAt, (Hood, Dent, 4), (RearBumper, Scratch, 2));
        var gateOutCorrection = Inspect(InspectionType.GateOut, GateOutAt.AddMinutes(10), (Hood, Dent, 4));

        // Given in a shuffled order: the comparison must not depend on the order of the list.
        var result = DamageComparison.Compare([gateOutCorrection, dischargeFirst, gateOutFirst, dischargeCorrection]);

        Assert.Same(dischargeCorrection, result.Discharge);
        Assert.Same(gateOutCorrection, result.GateOut);
        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(Hood, Dent, 4, 4, DamageChange.Unchanged), line);
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void Correction_OldInspectionAloneWouldGiveADifferentAnswer()
    {
        // Proves the test above can fail: with only the first inspections, the result differs.
        var result = DamageComparison.Compare([
            Inspect(InspectionType.Discharge, DischargeAt, (Hood, Dent, 2)),
            Inspect(InspectionType.GateOut, GateOutAt, (Hood, Dent, 4), (RearBumper, Scratch, 2)),
        ]);

        Assert.Equal(2, result.TerminalDamageCount);
    }

    [Fact]
    public void Correction_DischargeCorrectedAfterGateOutInspection_StillUsesLatestDischarge()
    {
        // The time of a correction does not matter, only that it is the latest of its type.
        var result = DamageComparison.Compare([
            Inspect(InspectionType.Discharge, DischargeAt, (Hood, Dent, 2)),
            Inspect(InspectionType.GateOut, GateOutAt, (Hood, Dent, 4)),
            Inspect(InspectionType.Discharge, GateOutAt.AddHours(1), (Hood, Dent, 4)),
        ]);

        Assert.Equal(DamageChange.Unchanged, Assert.Single(result.Lines).Change);
    }

    // ---------- More boundaries ----------

    [Fact]
    public void LowerSeverityAtGateOut_IsUnchanged()
    {
        var result = DamageComparison.Compare([
            Discharge((Hood, Dent, 3)),
            GateOut((Hood, Dent, 2)),
        ]);

        var line = Assert.Single(result.Lines);
        Assert.Equal(new DamageComparisonLine(Hood, Dent, 3, 2, DamageChange.Unchanged), line);
        Assert.False(line.IsTerminalDamage);
    }

    [Fact]
    public void WorseDamage_FromLowestToHighest_IsWorse()
    {
        var result = DamageComparison.Compare([
            Discharge((Hood, Dent, 1)),
            GateOut((Hood, Dent, 6)),
        ]);

        Assert.Equal(DamageChange.Worse, Assert.Single(result.Lines).Change);
    }

    [Fact]
    public void NoGateOutInspection_NothingToCompare()
    {
        var discharge = Discharge((Hood, Dent, 3));

        var result = DamageComparison.Compare([discharge]);

        Assert.Equal(ComparisonOutcome.NoGateOutInspection, result.Outcome);
        Assert.Same(discharge, result.Discharge);
        Assert.Null(result.GateOut);
        Assert.Empty(result.Lines);
        Assert.Equal(0, result.TerminalDamageCount);
    }

    [Fact]
    public void NoInspectionsAtAll_NothingToCompare()
    {
        var result = DamageComparison.Compare([]);

        Assert.Equal(ComparisonOutcome.NoGateOutInspection, result.Outcome);
        Assert.Null(result.Discharge);
        Assert.Null(result.GateOut);
        Assert.Empty(result.Lines);
    }

    [Fact]
    public void MixedLines_AreOrderedByAreaThenTypeAndOnlyNewAndWorseCount()
    {
        var result = DamageComparison.Compare([
            Discharge((RearBumper, Scratch, 2), (Hood, Dent, 2), (Hood, Scratch, 1)),
            GateOut((Hood, Dent, 2), (Hood, Scratch, 3), (FrontBumper, Dent, 4)),
        ]);

        Assert.Equal(
            [
                new DamageComparisonLine(FrontBumper, Dent, null, 4, DamageChange.New),
                new DamageComparisonLine(Hood, Scratch, 1, 3, DamageChange.Worse),
                new DamageComparisonLine(Hood, Dent, 2, 2, DamageChange.Unchanged),
                new DamageComparisonLine(RearBumper, Scratch, 2, null, DamageChange.NotFoundAtGateOut),
            ],
            result.Lines);
        Assert.Equal(2, result.TerminalDamageCount);
    }

    [Fact]
    public void InspectionsOfDifferentVehicles_Throws()
    {
        var mine = Discharge();
        var other = InspectFor(VehicleId + 1, InspectionType.GateOut, GateOutAt);

        Assert.Throws<ArgumentException>(() => DamageComparison.Compare([mine, other]));
    }
}
