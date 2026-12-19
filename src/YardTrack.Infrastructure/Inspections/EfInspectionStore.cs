using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Inspections;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Infrastructure.Inspections;

/// <summary>
/// SQL Server implementation of <see cref="IInspectionStore"/>. One DbContext per call.
/// A vehicle that gated out after it was loaded is caught by the concurrency token on
/// <c>GateOutAt</c> (UPDATE ... WHERE GateOutAt IS NULL hits no row), so it never gets an inspection.
/// </summary>
public sealed class EfInspectionStore : IInspectionStore
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public EfInspectionStore(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(v => v.Id == vehicleId, cancellationToken);
    }

    public async Task<bool> TryAddAsync(Vehicle vehicle, Inspection inspection, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Writes GateOutAt = NULL WHERE GateOutAt IS NULL: changes nothing, but fails if the vehicle
        // gated out after it was loaded. Same guard as EfYardStore.TryParkAsync.
        var entry = db.Attach(vehicle);
        var gateOut = entry.Property(v => v.GateOutAt);
        gateOut.OriginalValue = null;
        gateOut.IsModified = true;

        db.Inspections.Add(inspection); // its damage lines are inserted with it

        try
        {
            // One SaveChanges: the guard, the inspection and its lines are in one transaction.
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            return false;
        }
    }
}
