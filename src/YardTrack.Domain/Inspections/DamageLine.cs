namespace YardTrack.Domain.Inspections;

/// <summary>
/// One damage found in an inspection: area code + type code + severity, with an optional note.
/// Part of a signed-off <see cref="Inspection"/>, so it is never changed. Created only by <see cref="Inspection.Create"/>.
/// </summary>
public class DamageLine
{
    public const int CodeLength = 2;
    public const int MinSeverity = 1;
    public const int MaxSeverity = 6;
    public const int NoteMaxLength = 200;

    // For EF Core only.
    private DamageLine()
    {
        AreaCode = null!;
        TypeCode = null!;
    }

    internal DamageLine(string areaCode, string typeCode, int severity, string? note)
    {
        AreaCode = areaCode;
        TypeCode = typeCode;
        Severity = severity;
        Note = note;
    }

    public int Id { get; private set; }

    public int InspectionId { get; private set; }

    /// <summary>A code from <see cref="DamageCodes.Areas"/>.</summary>
    public string AreaCode { get; private set; }

    /// <summary>A code from <see cref="DamageCodes.Types"/>.</summary>
    public string TypeCode { get; private set; }

    /// <summary><see cref="MinSeverity"/> to <see cref="MaxSeverity"/>; higher is worse.</summary>
    public int Severity { get; private set; }

    /// <summary>Trimmed; null when nothing was written.</summary>
    public string? Note { get; private set; }
}
