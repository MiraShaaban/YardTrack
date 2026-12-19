using Microsoft.EntityFrameworkCore;
using YardTrack.Domain.Billing;

namespace YardTrack.Infrastructure.Billing;

/// <summary>One vehicle visit with its customer's tariff, plus the names the billing page shows.</summary>
public sealed record BillingVisitItem(StayToBill Stay, string Vin, string CustomerName);

/// <summary>Read-only query for the billing page. Calculating the bill is done by <see cref="StorageBilling"/>.</summary>
public sealed class BillingQuery
{
    private readonly IDbContextFactory<YardTrackDbContext> _contextFactory;

    public BillingQuery(IDbContextFactory<YardTrackDbContext> contextFactory)
    {
        _contextFactory = contextFactory;
    }

    /// <summary>
    /// Every vehicle visit, gated out or not. The as-of filter needs the terminal-local gate-in date,
    /// so it is applied by <see cref="StorageBilling.Bill"/>, not in SQL.
    /// </summary>
    public async Task<IReadOnlyList<BillingVisitItem>> VisitsAsync(CancellationToken cancellationToken = default)
    {
        await using var db = await _contextFactory.CreateDbContextAsync(cancellationToken);

        var rows = await (
                from v in db.Vehicles.AsNoTracking()
                join c in db.Customers on v.CustomerId equals c.Id
                select new { v.Id, v.Vin, v.CustomerId, CustomerName = c.Name, v.GateInAt, v.GateOutAt, c.FreeDays, c.DailyRate, c.Currency })
            .ToListAsync(cancellationToken);

        return rows
            .Select(r => new BillingVisitItem(
                new StayToBill(r.Id, r.CustomerId, r.GateInAt, r.GateOutAt, r.FreeDays, r.DailyRate, r.Currency),
                r.Vin.Value,
                r.CustomerName))
            .ToList();
    }
}
