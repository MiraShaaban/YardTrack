using Microsoft.EntityFrameworkCore;

namespace YardTrack.Infrastructure.Lookups;

/// <summary>An id and the text to show for it in a dropdown.</summary>
public sealed record LookupItem(int Id, string Text);

/// <summary>Read-only lists for the check-in dropdowns.</summary>
public sealed class LookupQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public LookupQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    public async Task<IReadOnlyList<LookupItem>> CustomersAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .Select(c => new LookupItem(c.Id, c.Name))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<LookupItem>> VoyagesAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);
        return await db.Voyages
            .AsNoTracking()
            .OrderBy(v => v.VesselName)
            .ThenBy(v => v.VoyageNumber)
            .Select(v => new LookupItem(v.Id, v.VesselName + " / " + v.VoyageNumber))
            .ToListAsync(cancellationToken);
    }
}
