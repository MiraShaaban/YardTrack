namespace YardTrack.Domain.Inspections;

/// <summary>When the inspection was done. Stored as text, so reordering the enum can't change existing rows.</summary>
public enum InspectionType
{
    /// <summary>When the vehicle was unloaded from the ship (or arrived): the state the terminal received it in.</summary>
    Discharge,

    /// <summary>When the vehicle leaves the terminal: the state the terminal hands it over in.</summary>
    GateOut,
}
