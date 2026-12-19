namespace YardTrack.Domain.Inspections;

/// <summary>
/// One inspection of one vehicle visit, signed off when it is saved: it is never edited or deleted.
/// A correction is a new inspection of the same type; the old one stays as history.
/// No damage lines means "no damage". The only way to get a new one is <see cref="Create"/>.
/// </summary>
public class Inspection
{
    public const int InspectorMaxLength = 100;

    private readonly List<DamageLine> _damageLines = [];

    // For EF Core only.
    private Inspection()
    {
        Inspector = null!;
    }

    private Inspection(int vehicleId, InspectionType type, string inspector, DateTimeOffset inspectedAt, List<DamageLine> damageLines)
    {
        VehicleId = vehicleId;
        Type = type;
        Inspector = inspector;
        InspectedAt = inspectedAt;
        _damageLines = damageLines;
    }

    public int Id { get; private set; }

    public int VehicleId { get; private set; }

    public InspectionType Type { get; private set; }

    /// <summary>Name of the person who signed the inspection off. Trimmed.</summary>
    public string Inspector { get; private set; }

    /// <summary>When it was signed off, in UTC.</summary>
    public DateTimeOffset InspectedAt { get; private set; }

    public IReadOnlyList<DamageLine> DamageLines => _damageLines;

    /// <summary>
    /// Validates and creates a signed-off inspection. Inspector and notes are trimmed; an empty note
    /// becomes null. Lines are checked in order and the first failing line is reported with its number.
    /// The vehicle rules (exists, in terminal) are checked by <see cref="InspectionRecorder"/>.
    /// </summary>
    public static InspectionResult Create(
        int vehicleId,
        InspectionType type,
        string? inspector,
        IReadOnlyList<DamageLineInput> lines,
        DateTimeOffset inspectedAt)
    {
        ArgumentNullException.ThrowIfNull(lines);

        if (string.IsNullOrWhiteSpace(inspector))
        {
            return InspectionResult.Failure(InspectionError.InspectorRequired);
        }

        var trimmedInspector = inspector.Trim();
        if (trimmedInspector.Length > InspectorMaxLength)
        {
            return InspectionResult.Failure(InspectionError.InspectorTooLong);
        }

        var damageLines = new List<DamageLine>(lines.Count);
        var seen = new HashSet<(string Area, string Type)>();
        for (var i = 0; i < lines.Count; i++)
        {
            var lineNumber = i + 1;
            var line = lines[i];

            if (!DamageCodes.IsKnownArea(line.AreaCode))
            {
                return InspectionResult.LineFailure(InspectionError.UnknownAreaCode, lineNumber);
            }

            if (!DamageCodes.IsKnownType(line.TypeCode))
            {
                return InspectionResult.LineFailure(InspectionError.UnknownTypeCode, lineNumber);
            }

            if (line.Severity is < DamageLine.MinSeverity or > DamageLine.MaxSeverity)
            {
                return InspectionResult.LineFailure(InspectionError.SeverityOutOfRange, lineNumber);
            }

            var note = string.IsNullOrWhiteSpace(line.Note) ? null : line.Note.Trim();
            if (note is { Length: > DamageLine.NoteMaxLength })
            {
                return InspectionResult.LineFailure(InspectionError.NoteTooLong, lineNumber);
            }

            // Known codes are never null here.
            if (!seen.Add((line.AreaCode!, line.TypeCode!)))
            {
                return InspectionResult.LineFailure(InspectionError.DuplicateDamageLine, lineNumber);
            }

            damageLines.Add(new DamageLine(line.AreaCode!, line.TypeCode!, line.Severity, note));
        }

        return InspectionResult.Success(new Inspection(vehicleId, type, trimmedInspector, inspectedAt, damageLines));
    }
}
