using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Infrastructure.Vehicles;

/// <summary>One row of the vehicles list, with customer and voyage names joined in.</summary>
public sealed record VehicleListItem(
    int Id,
    string Vin,
    string Make,
    string Model,
    Market Market,
    string CustomerName,
    string VesselName,
    string VoyageNumber,
    DateTimeOffset GateInAt,
    DateTimeOffset? GateOutAt);

/// <summary>Read-only query for the vehicles list page.</summary>
public sealed class VehicleListQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public VehicleListQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <param name="inTerminalOnly">True: only vehicles gated in and not yet gated out. False: every visit.</param>
    public async Task<IReadOnlyList<VehicleListItem>> ListAsync(bool inTerminalOnly, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var vehicles = db.Vehicles.AsNoTracking();
        if (inTerminalOnly)
        {
            vehicles = vehicles.Where(v => v.GateOutAt == null);
        }

        var rows = await (
                from v in vehicles
                join c in db.Customers on v.CustomerId equals c.Id
                join y in db.Voyages on v.VoyageId equals y.Id
                orderby v.GateInAt descending, v.Id descending
                select new { v.Id, v.Vin, v.Make, v.Model, v.Market, CustomerName = c.Name, y.VesselName, y.VoyageNumber, v.GateInAt, v.GateOutAt })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new VehicleListItem(r.Id, r.Vin.Value, r.Make, r.Model, r.Market, r.CustomerName, r.VesselName, r.VoyageNumber, r.GateInAt, r.GateOutAt))
            .ToList();
    }
}
