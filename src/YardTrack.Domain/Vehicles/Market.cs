namespace YardTrack.Domain.Vehicles;

/// <summary>The market a vehicle is built for. Decides whether the VIN check digit is required.</summary>
public enum Market
{
    /// <summary>US and Canada: VIN check digit (position 9) is required.</summary>
    NorthAmerica,

    /// <summary>Any other market: position 9 can be any allowed character.</summary>
    Other,
}
