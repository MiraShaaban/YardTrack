using System.Diagnostics.CodeAnalysis;

namespace YardTrack.Domain.Inspections;

/// <summary>Outcome of creating or recording an inspection: a valid <see cref="Inspection"/> or the reason it was rejected.</summary>
public sealed class InspectionResult
{
    private InspectionResult(Inspection? inspection, InspectionError? error, int? lineNumber)
    {
        Inspection = inspection;
        Error = error;
        LineNumber = lineNumber;
    }

    [MemberNotNullWhen(true, nameof(Inspection))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsValid => Inspection is not null;

    public Inspection? Inspection { get; }

    public InspectionError? Error { get; }

    /// <summary>1-based number of the damage line that failed; set only for line errors.</summary>
    public int? LineNumber { get; }

    internal static InspectionResult Success(Inspection inspection) => new(inspection, null, null);

    internal static InspectionResult Failure(InspectionError error) => new(null, error, null);

    internal static InspectionResult LineFailure(InspectionError error, int lineNumber) => new(null, error, lineNumber);
}
