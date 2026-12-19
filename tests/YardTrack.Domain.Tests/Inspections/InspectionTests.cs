using YardTrack.Domain.Inspections;

namespace YardTrack.Domain.Tests.Inspections;

public class InspectionTests
{
    private const int VehicleId = 7;
    private static readonly DateTimeOffset At = new(2026, 12, 19, 10, 0, 0, TimeSpan.Zero);

    private static InspectionResult Create(string? inspector = "Rami", params DamageLineInput[] lines) =>
        Inspection.Create(VehicleId, InspectionType.Discharge, inspector, lines, At);

    private static DamageLineInput Line(string? area = "01", string? type = "01", int severity = 3, string? note = null) =>
        new(area, type, severity, note);

    // ---------- Valid ----------

    [Fact]
    public void Create_Valid_KeepsAllValues()
    {
        var result = Inspection.Create(VehicleId, InspectionType.GateOut, "Rami", [Line("02", "03", 4, "near the badge")], At);

        Assert.True(result.IsValid);
        Assert.Null(result.Error);
        Assert.Null(result.LineNumber);
        var inspection = result.Inspection;
        Assert.Equal(VehicleId, inspection.VehicleId);
        Assert.Equal(InspectionType.GateOut, inspection.Type);
        Assert.Equal("Rami", inspection.Inspector);
        Assert.Equal(At, inspection.InspectedAt);
        var line = Assert.Single(inspection.DamageLines);
        Assert.Equal("02", line.AreaCode);
        Assert.Equal("03", line.TypeCode);
        Assert.Equal(4, line.Severity);
        Assert.Equal("near the badge", line.Note);
    }

    [Fact]
    public void Create_NoDamageLines_IsValidAndMeansNoDamage()
    {
        var result = Create();

        Assert.True(result.IsValid);
        Assert.Empty(result.Inspection.DamageLines);
    }

    [Fact]
    public void Create_KeepsLineOrder()
    {
        var result = Create("Rami", Line("05", "02"), Line("01", "01"));

        Assert.True(result.IsValid);
        Assert.Equal(["05", "01"], result.Inspection.DamageLines.Select(l => l.AreaCode));
    }

    // ---------- Inspector ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_NoInspector_ReturnsInspectorRequired(string? inspector)
    {
        var result = Create(inspector);

        Assert.False(result.IsValid);
        Assert.Equal(InspectionError.InspectorRequired, result.Error);
        Assert.Null(result.LineNumber);
    }

    [Fact]
    public void Create_Inspector_IsTrimmed()
    {
        var result = Create("  Rami Haddad  ");

        Assert.Equal("Rami Haddad", result.Inspection?.Inspector);
    }

    [Fact]
    public void Create_InspectorAtMaxLength_IsValid()
    {
        var result = Create(new string('a', Inspection.InspectorMaxLength));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_InspectorOneOverMaxLength_ReturnsInspectorTooLong()
    {
        var result = Create(new string('a', Inspection.InspectorMaxLength + 1));

        Assert.Equal(InspectionError.InspectorTooLong, result.Error);
    }

    [Fact]
    public void Create_InspectorAtMaxLengthAfterTrimming_IsValid()
    {
        var result = Create("  " + new string('a', Inspection.InspectorMaxLength) + "  ");

        Assert.True(result.IsValid);
    }

    // ---------- Codes ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("001")]
    [InlineData("99")]
    [InlineData(" 01")]
    public void Create_UnknownAreaCode_ReturnsUnknownAreaCode(string? area)
    {
        var result = Create("Rami", Line(area: area));

        Assert.Equal(InspectionError.UnknownAreaCode, result.Error);
        Assert.Equal(1, result.LineNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("1")]
    [InlineData("001")]
    [InlineData("99")]
    public void Create_UnknownTypeCode_ReturnsUnknownTypeCode(string? type)
    {
        var result = Create("Rami", Line(type: type));

        Assert.Equal(InspectionError.UnknownTypeCode, result.Error);
        Assert.Equal(1, result.LineNumber);
    }

    // ---------- Severity ----------

    [Theory]
    [InlineData(1)]
    [InlineData(6)]
    public void Create_SeverityAtBoundary_IsValid(int severity)
    {
        var result = Create("Rami", Line(severity: severity));

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(7)]
    [InlineData(-1)]
    public void Create_SeverityOutOfRange_ReturnsSeverityOutOfRange(int severity)
    {
        var result = Create("Rami", Line(severity: severity));

        Assert.Equal(InspectionError.SeverityOutOfRange, result.Error);
        Assert.Equal(1, result.LineNumber);
    }

    // ---------- Note ----------

    [Fact]
    public void Create_NoteAtMaxLength_IsValid()
    {
        var result = Create("Rami", Line(note: new string('n', DamageLine.NoteMaxLength)));

        Assert.True(result.IsValid);
    }

    [Fact]
    public void Create_NoteOneOverMaxLength_ReturnsNoteTooLong()
    {
        var result = Create("Rami", Line(note: new string('n', DamageLine.NoteMaxLength + 1)));

        Assert.Equal(InspectionError.NoteTooLong, result.Error);
        Assert.Equal(1, result.LineNumber);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Create_EmptyNote_IsStoredAsNull(string? note)
    {
        var result = Create("Rami", Line(note: note));

        Assert.Null(Assert.Single(result.Inspection!.DamageLines).Note);
    }

    [Fact]
    public void Create_Note_IsTrimmed()
    {
        var result = Create("Rami", Line(note: "  left side  "));

        Assert.Equal("left side", Assert.Single(result.Inspection!.DamageLines).Note);
    }

    // ---------- Duplicates ----------

    [Fact]
    public void Create_SameAreaAndTypeTwice_ReturnsDuplicateDamageLineOnSecondLine()
    {
        var result = Create("Rami", Line("01", "02", 2), Line("03", "01"), Line("01", "02", 5));

        Assert.Equal(InspectionError.DuplicateDamageLine, result.Error);
        Assert.Equal(3, result.LineNumber);
    }

    [Fact]
    public void Create_SameAreaDifferentType_IsValid()
    {
        var result = Create("Rami", Line("01", "01"), Line("01", "02"));

        Assert.True(result.IsValid);
        Assert.Equal(2, result.Inspection.DamageLines.Count);
    }

    [Fact]
    public void Create_SameTypeDifferentArea_IsValid()
    {
        var result = Create("Rami", Line("01", "01"), Line("02", "01"));

        Assert.True(result.IsValid);
    }

    // ---------- Order of checks ----------

    [Fact]
    public void Create_ErrorOnSecondLine_ReportsLineNumberTwo()
    {
        var result = Create("Rami", Line(), Line(severity: 9));

        Assert.Equal(InspectionError.SeverityOutOfRange, result.Error);
        Assert.Equal(2, result.LineNumber);
    }

    [Fact]
    public void Create_InspectorMissingAndBadLine_ReportsInspectorFirst()
    {
        var result = Create(null, Line(area: "99"));

        Assert.Equal(InspectionError.InspectorRequired, result.Error);
        Assert.Null(result.LineNumber);
    }

    [Fact]
    public void Create_LineWithSeveralErrors_ReportsAreaFirst()
    {
        var result = Create("Rami", Line(area: "99", type: "99", severity: 0, note: new string('n', 300)));

        Assert.Equal(InspectionError.UnknownAreaCode, result.Error);
    }

    [Fact]
    public void Create_BadLineBeforeDuplicate_ReportsFirstFailingLine()
    {
        var result = Create("Rami", Line("01", "01"), Line(severity: 0), Line("01", "01"));

        Assert.Equal(InspectionError.SeverityOutOfRange, result.Error);
        Assert.Equal(2, result.LineNumber);
    }
}
