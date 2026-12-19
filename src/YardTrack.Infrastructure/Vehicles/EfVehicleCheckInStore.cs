using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Vehicles;

namespace YardTrack.Infrastructure.Vehicles;

/// <summary>SQL Server implementation of <see cref="IVehicleCheckInStore"/>. One DbContext per call.</summary>
public sealed class EfVehicleCheckInStore : IVehicleCheckInStore
{
    private const string InTerminalIndexName = "IX_Vehicles_Vin_InTerminal";

    // SQL Server error numbers for a unique index / unique constraint violation.
    private const int DuplicateKeyRow = 2601;
    private const int UniqueConstraintViolation = 2627;

    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public EfVehicleCheckInStore(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<bool> IsInTerminalAsync(Vin vin, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Vehicles.AnyAsync(v => v.Vin == vin && v.GateOutAt == null, cancellationToken);
    }

    public async Task<bool> TryAddAsync(Vehicle vehicle, CancellationToken cancellationToken)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        db.Vehicles.Add(vehicle);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException ex) when (IsInTerminalIndexViolation(ex))
        {
            return false;
        }
    }

    private static bool IsInTerminalIndexViolation(DbUpdateException ex) =>
        ex.InnerException is SqlException sql
        && sql.Number is DuplicateKeyRow or UniqueConstraintViolation
        && sql.Message.Contains(InTerminalIndexName, StringComparison.Ordinal);
}
