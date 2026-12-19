namespace YardTrack.Domain.Inspections;

/// <summary>Why an inspection was rejected. When several rules fail, the first one in this order is reported.</summary>
public enum InspectionError
{
    /// <summary>No vehicle with this id.</summary>
    VehicleNotFound,

    /// <summary>The vehicle has already gated out; no inspections after gate-out.</summary>
    VehicleNotInTerminal,

    /// <summary>Inspector was null, empty or only whitespace.</summary>
    InspectorRequired,

    /// <summary>Inspector is longer than <see cref="Inspection.InspectorMaxLength"/> after trimming.</summary>
    InspectorTooLong,

    /// <summary>A line's area code is not in <see cref="DamageCodes.Areas"/>. See <see cref="InspectionResult.LineNumber"/>.</summary>
    UnknownAreaCode,

    /// <summary>A line's type code is not in <see cref="DamageCodes.Types"/>. See <see cref="InspectionResult.LineNumber"/>.</summary>
    UnknownTypeCode,

    /// <summary>A line's severity is not between <see cref="DamageLine.MinSeverity"/> and <see cref="DamageLine.MaxSeverity"/>.</summary>
    SeverityOutOfRange,

    /// <summary>A line's note is longer than <see cref="DamageLine.NoteMaxLength"/> after trimming.</summary>
    NoteTooLong,

    /// <summary>A line has the same area + type as an earlier line of the same inspection.</summary>
    DuplicateDamageLine,

    /// <summary>The vehicle gated out (by another user) between loading and saving.</summary>
    ChangedByAnotherUser,
}
