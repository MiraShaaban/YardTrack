using YardTrack.Domain.Vehicles;

namespace YardTrack.Web.Vehicles;

/// <summary>What the user typed on the check-in page. Validation happens in the Domain.</summary>
public sealed class CheckInForm
{
    public string? Vin { get; set; }

    public string? Make { get; set; }

    public string? Model { get; set; }

    /// <summary>Null until the user chooses; there is deliberately no default.</summary>
    public Market? Market { get; set; }

    /// <summary>0 = not chosen.</summary>
    public int CustomerId { get; set; }

    /// <summary>0 = not chosen.</summary>
    public int VoyageId { get; set; }
}
