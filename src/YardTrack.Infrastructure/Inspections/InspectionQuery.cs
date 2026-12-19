using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Inspections;

namespace YardTrack.Infrastructure.Inspections;

/// <summary>The vehicle shown at the top of the inspections page.</summary>
public sealed record InspectionVehicleItem(
    int Id,
    string Vin,
    string Make,
    string Model,
    DateTimeOffset GateInAt,
    DateTimeOffset? GateOutAt)
{
    public bool IsInTerminal => GateOutAt is null;
}

/// <summary>Read-only queries for the inspections page.</summary>
public sealed class InspectionQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public InspectionQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>The vehicle visit, or null when there is none with this id.</summary>
    public async Task<InspectionVehicleItem?> VehicleAsync(int vehicleId, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var row = await db.Vehicles
            .AsNoTracking()
            .Where(v => v.Id == vehicleId)
            .Select(v => new { v.Id, v.Vin, v.Make, v.Model, v.GateInAt, v.GateOutAt })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : new InspectionVehicleItem(row.Id, row.Vin.Value, row.Make, row.Model, row.GateInAt, row.GateOutAt);
    }

    /// <summary>All inspections of one vehicle visit with their damage lines, latest first.</summary>
    public async Task<IReadOnlyList<Inspection>> InspectionsAsync(int vehicleId, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await db.Inspections
            .AsNoTracking()
            .Include(i => i.DamageLines)
            .Where(i => i.VehicleId == vehicleId)
            .OrderByDescending(i => i.InspectedAt)
            .ThenByDescending(i => i.Id)
            .ToListAsync(cancellationToken);
    }
}
