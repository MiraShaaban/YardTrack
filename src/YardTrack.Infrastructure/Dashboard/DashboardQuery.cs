using Microsoft.EntityFrameworkCore;

namespace YardTrack.Infrastructure.Dashboard;

/// <summary>
/// The dashboard's counts. "In the terminal" = not gated out; "used slot" = a slot with a current
/// (not released) assignment. Every number is a COUNT in SQL.
/// </summary>
public sealed record DashboardCounts(int InTerminal, int SlotsTotal, int SlotsUsed, int SlotsFree, int Parked, int NotParked);

/// <summary>Vehicles in the terminal from one voyage.</summary>
public sealed record VoyageCountItem(string VesselName, string VoyageNumber, int Count);

/// <summary>Read-only queries for the dashboard. Storage charges come from <see cref="Billing.BillingQuery"/>.</summary>
public sealed class DashboardQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public DashboardQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<DashboardCounts> CountsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var inTerminal = db.Vehicles.AsNoTracking().Where(v => v.GateOutAt == null);
        var currentAssignments = db.SlotAssignments.AsNoTracking().Where(a => a.ReleasedAt == null);

        var inTerminalCount = await inTerminal.CountAsync(cancellationToken);
        var slotsTotal = await db.YardSlots.AsNoTracking().CountAsync(cancellationToken);
        var slotsUsed = await currentAssignments.CountAsync(cancellationToken);
        var slotsFree = await db.YardSlots
            .AsNoTracking()
            .Where(s => !db.SlotAssignments.Any(a => a.YardSlotId == s.Id && a.ReleasedAt == null))
            .CountAsync(cancellationToken);
        var parked = await inTerminal
            .Where(v => db.SlotAssignments.Any(a => a.VehicleId == v.Id && a.ReleasedAt == null))
            .CountAsync(cancellationToken);
        var notParked = await inTerminal
            .Where(v => !db.SlotAssignments.Any(a => a.VehicleId == v.Id && a.ReleasedAt == null))
            .CountAsync(cancellationToken);

        return new DashboardCounts(inTerminalCount, slotsTotal, slotsUsed, slotsFree, parked, notParked);
    }

    /// <summary>Vehicles in the terminal per voyage, by vessel then voyage number. Voyages with none are left out.</summary>
    public async Task<IReadOnlyList<VoyageCountItem>> VehiclesPerVoyageAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        return await VehiclesPerVoyage(db).ToListAsync(cancellationToken);
    }

    /// <summary>The per-voyage query itself; public so its SQL can be shown with ToQueryString.</summary>
    public static IQueryable<VoyageCountItem> VehiclesPerVoyage(YardTrackDbContext db) =>
        from v in db.Vehicles.AsNoTracking()
        where v.GateOutAt == null
        join y in db.Voyages on v.VoyageId equals y.Id
        group v by new { y.Id, y.VesselName, y.VoyageNumber } into g
        orderby g.Key.VesselName, g.Key.VoyageNumber
        select new VoyageCountItem(g.Key.VesselName, g.Key.VoyageNumber, g.Count());
}
