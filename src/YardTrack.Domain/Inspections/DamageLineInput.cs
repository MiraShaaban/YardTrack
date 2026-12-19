namespace YardTrack.Domain.Inspections;

/// <summary>One damage line as entered, before validation by <see cref="Inspection.Create"/>.</summary>
public sealed record DamageLineInput(string? AreaCode, string? TypeCode, int Severity, string? Note);
