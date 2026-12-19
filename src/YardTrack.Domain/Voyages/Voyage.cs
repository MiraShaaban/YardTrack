namespace YardTrack.Domain.Voyages;

/// <summary>One trip of a vessel. Vessel name + voyage number together are unique.</summary>
public class Voyage
{
    public Voyage(string vesselName, string voyageNumber)
    {
        VesselName = vesselName;
        VoyageNumber = voyageNumber;
    }

    public int Id { get; private set; }

    /// <summary>Required, max 100 characters (enforced by the database for now).</summary>
    public string VesselName { get; private set; }

    /// <summary>Required, max 20 characters (enforced by the database for now).</summary>
    public string VoyageNumber { get; private set; }
}
