using YardTrack.Domain.Inspections;

namespace YardTrack.Web.Inspections;

/// <summary>
/// Human messages for <see cref="InspectionError"/>. Every enum value has a message; a new value
/// without one throws, so it is noticed at once.
/// </summary>
public static class InspectionErrorMessages
{
    /// <param name="result">A failed result.</param>
    public static string For(InspectionResult result)
    {
        if (result.IsValid)
        {
            throw new ArgumentException("The result is valid; there is no error to show.", nameof(result));
        }

        var message = For(result.Error.Value);
        return result.LineNumber is { } line ? $"Damage line {line}: {message}" : message;
    }

    public static string For(InspectionError error) => error switch
    {
        InspectionError.VehicleNotFound => "This vehicle was not found. Refresh the page.",
        InspectionError.VehicleNotInTerminal => "This vehicle has already gated out. Inspections can only be added while it is in the terminal.",
        InspectionError.InspectorRequired => "Enter the inspector's name.",
        InspectionError.InspectorTooLong => $"Inspector name can be at most {Inspection.InspectorMaxLength} characters.",
        InspectionError.UnknownAreaCode => "Choose an area.",
        InspectionError.UnknownTypeCode => "Choose a damage type.",
        InspectionError.SeverityOutOfRange => $"Choose a severity from {DamageLine.MinSeverity} to {DamageLine.MaxSeverity}.",
        InspectionError.NoteTooLong => $"Note can be at most {DamageLine.NoteMaxLength} characters.",
        InspectionError.DuplicateDamageLine => "The same area and damage type is already on an earlier line. Use one line and the highest severity.",
        InspectionError.ChangedByAnotherUser => "Someone else gated this vehicle out a moment ago. The inspection was not saved.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "No message for this inspection error."),
    };
}
