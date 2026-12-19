using YardTrack.Domain.Vehicles;

namespace YardTrack.Web.Vehicles;

/// <summary>Display names for <see cref="Market"/>.</summary>
public static class MarketNames
{
    public static string For(Market market) => market switch
    {
        Market.NorthAmerica => "North America",
        Market.Other => "Other",
        _ => throw new ArgumentOutOfRangeException(nameof(market), market, "No display name for this market."),
    };
}
