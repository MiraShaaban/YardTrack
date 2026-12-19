using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Vehicles;
using YardTrack.Domain.Yard;
using YardTrack.Infrastructure.Configurations;

namespace YardTrack.Infrastructure.Yard;

/// <summary>
/// SQL Server implementation of <see cref="IYardStore"/>. One DbContext per call, so entities
/// arrive detached and are attached again to save. Lost races are caught by the database:
/// the filtered unique indexes (two current assignments) and the concurrency tokens on
/// <c>ReleasedAt</c> / <c>GateOutAt</c> (UPDATE ... WHERE ... IS NULL hits no row).
/// </summary>
public sealed class EfYardStore : IYardStore
{
    // SQL Server error numbers for a unique index / unique constraint violation.
    private const int DuplicateKeyRow = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public EfYardStore(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<Vehicle?> FindVehicleAsync(int vehicleId, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Vehicles.AsNoTracking().SingleOrDefaultAsync(v => v.Id == vehicleId, cancellationToken);
    }

    public async Task<bool> SlotExistsAsync(int yardSlotId, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.YardSlots.AnyAsync(s => s.Id == yardSlotId, cancellationToken);
    }

    public async Task<bool> IsSlotOccupiedAsync(int yardSlotId, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.SlotAssignments.AnyAsync(a => a.YardSlotId == yardSlotId && a.ReleasedAt == null, cancellationToken);
    }

    public async Task<SlotAssignment?> FindCurrentAssignmentAsync(int vehicleId, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.SlotAssignments
            .AsNoTracking()
            .SingleOrDefaultAsync(a => a.VehicleId == vehicleId && a.ReleasedAt == null, cancellationToken);
    }

    public async Task<YardSaveOutcome> TryParkAsync(Vehicle vehicle, SlotAssignment added, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Writes GateOutAt = NULL WHERE GateOutAt IS NULL: changes nothing, but fails if the
        // vehicle gated out after it was loaded, so a gated-out vehicle is never parked.
        GuardStillCurrent(db, vehicle, v => v.GateOutAt);
        db.SlotAssignments.Add(added);

        return await SaveAsync(db, cancellationToken);
    }

    public async Task<YardSaveOutcome> TryMoveAsync(SlotAssignment released, SlotAssignment added, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        // Two SaveChanges in one transaction: the release must reach the database before the
        // insert, or the new row would clash with the old one in the "current per vehicle" index.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);

        GuardStillCurrent(db, released, a => a.ReleasedAt);
        var outcome = await SaveAsync(db, cancellationToken);
        if (outcome != YardSaveOutcome.Saved)
        {
            return outcome; // disposing the transaction rolls it back
        }

        db.SlotAssignments.Add(added);
        outcome = await SaveAsync(db, cancellationToken);
        if (outcome != YardSaveOutcome.Saved)
        {
            return outcome;
        }

        await transaction.CommitAsync(cancellationToken);
        return YardSaveOutcome.Saved;
    }

    public async Task<YardSaveOutcome> TryGateOutAsync(Vehicle vehicle, SlotAssignment? released, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        GuardStillCurrent(db, vehicle, v => v.GateOutAt);
        if (released is not null)
        {
            GuardStillCurrent(db, released, a => a.ReleasedAt);
        }

        // One SaveChanges: both updates are in one transaction.
        return await SaveAsync(db, cancellationToken);
    }

    /// <summary>
    /// Attaches the entity and marks <paramref name="token"/> as modified with original value null,
    /// so the UPDATE only hits the row while that column is still NULL in the database.
    /// </summary>
    private static void GuardStillCurrent<TEntity>(
        YardTrackDbContext db,
        TEntity entity,
        System.Linq.Expressions.Expression<Func<TEntity, DateTimeOffset?>> token)
        where TEntity : class
    {
        var entry = db.Attach(entity);
        var property = entry.Property(token);
        property.OriginalValue = null;
        property.IsModified = true;
    }

    private static async Task<YardSaveOutcome> SaveAsync(YardTrackDbContext db, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return YardSaveOutcome.Saved;
        }
        catch (DbUpdateConcurrencyException)
        {
            return YardSaveOutcome.ChangedByAnotherUser;
        }
        catch (DbUpdateException ex) when (IsUniqueIndexViolation(ex, SlotAssignmentConfiguration.SlotCurrentIndexName))
        {
            return YardSaveOutcome.SlotTaken;
        }
        catch (DbUpdateException ex) when (IsUniqueIndexViolation(ex, SlotAssignmentConfiguration.VehicleCurrentIndexName))
        {
            return YardSaveOutcome.VehicleAlreadyParked;
        }
    }

    private static bool IsUniqueIndexViolation(DbUpdateException ex, string indexName) =>
        ex.InnerException is SqlException sql
        && sql.Number is DuplicateKeyRow or UniqueConstraintViolation
        && sql.Message.Contains(indexName, StringComparison.Ordinal);
}
