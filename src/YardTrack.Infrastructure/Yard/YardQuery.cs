using Microsoft.EntityFrameworkCore;

namespace YardTrack.Infrastructure.Yard;

/// <summary>One slot of the yard grid. Vehicle fields are null when the slot is free.</summary>
public sealed record YardSlotItem(int Id, string Row, int Number, int? VehicleId, string? Vin)
{
    public string Label => Row + Number;

    public bool IsOccupied => VehicleId is not null;
}

/// <summary>A vehicle in the terminal that is not in any slot.</summary>
public sealed record UnparkedVehicleItem(int Id, string Vin, string Make, string Model);

/// <summary>One row of a vehicle's slot history. <see cref="ReleasedAt"/> is null for the current slot.</summary>
public sealed record SlotHistoryItem(string SlotLabel, DateTimeOffset AssignedAt, DateTimeOffset? ReleasedAt);

/// <summary>Read-only queries for the yard page.</summary>
public sealed class YardQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public YardQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>Every slot, ordered by row then number, with the vehicle currently in it.</summary>
    public async Task<IReadOnlyList<YardSlotItem>> SlotsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var current =
            from a in db.SlotAssignments
            where a.ReleasedAt == null
            join v in db.Vehicles on a.VehicleId equals v.Id
            select new { a.YardSlotId, VehicleId = v.Id, v.Vin };

        var rows = await (
                from s in db.YardSlots.AsNoTracking()
                join c in current on s.Id equals c.YardSlotId into occupants
                from c in occupants.DefaultIfEmpty()
                orderby s.Row, s.Number
                select new { s.Id, s.Row, s.Number, VehicleId = (int?)c.VehicleId, c.Vin })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new YardSlotItem(r.Id, r.Row, r.Number, r.VehicleId, r.Vin?.Value))
            .ToList();
    }

    /// <summary>Vehicles in the terminal (not gated out) without a current slot, by VIN.</summary>
    public async Task<IReadOnlyList<UnparkedVehicleItem>> UnparkedVehiclesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var rows = await db.Vehicles
            .AsNoTracking()
            .Where(v => v.GateOutAt == null)
            .Where(v => !db.SlotAssignments.Any(a => a.VehicleId == v.Id && a.ReleasedAt == null))
            .OrderBy(v => v.Vin)
            .Select(v => new { v.Id, v.Vin, v.Make, v.Model })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new UnparkedVehicleItem(r.Id, r.Vin.Value, r.Make, r.Model)).ToList();
    }

    /// <summary>All slot assignments of one vehicle visit, oldest first.</summary>
    public async Task<IReadOnlyList<SlotHistoryItem>> HistoryAsync(int vehicleId, CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var rows = await (
                from a in db.SlotAssignments.AsNoTracking()
                where a.VehicleId == vehicleId
                join s in db.YardSlots on a.YardSlotId equals s.Id
                orderby a.AssignedAt, a.Id
                select new { s.Row, s.Number, a.AssignedAt, a.ReleasedAt })
            .ToListAsync(cancellationToken);

        return rows.Select(r => new SlotHistoryItem(r.Row + r.Number, r.AssignedAt, r.ReleasedAt)).ToList();
    }
}
