using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Customers;
using YardTrack.Domain.Voyages;

namespace YardTrack.Infrastructure.Seeding;

/// <summary>
/// Test customers and voyages for local development. Call it only in the Development environment;
/// it is not a migration, so it never reaches production. Safe to run on every start: each table
/// is filled only when it is empty.
/// </summary>
public static class DevelopmentSeeder
{
    public static async Task SeedAsync(IDbContextFactory<YardTrackDbContext> contextFactory, CancellationToken cancellationToken = default)
    {
        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);

        if (!await db.Customers.AnyAsync(cancellationToken))
        {
            db.Customers.AddRange(
                new Customer("Cedar Motors"),
                new Customer("Levant Auto Imports"),
                new Customer("Phoenicia Car Distribution"));
        }

        if (!await db.Voyages.AnyAsync(cancellationToken))
        {
            db.Voyages.AddRange(
                new Voyage("Cedar Express", "0124A"),
                new Voyage("Levant Star", "25W03"),
                new Voyage("Med Horizon", "117E"));
        }

        await db.SaveChangesAsync(cancellationToken);
    }
}
