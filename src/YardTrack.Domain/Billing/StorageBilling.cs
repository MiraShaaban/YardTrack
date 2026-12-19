namespace YardTrack.Domain.Billing;

/// <summary>One vehicle visit to bill, with its customer's tariff. Instants are stored UTC.</summary>
public sealed record StayToBill(
    int VehicleId,
    int CustomerId,
    DateTimeOffset GateInAt,
    DateTimeOffset? GateOutAt,
    int FreeDays,
    decimal DailyRate,
    string Currency);

/// <summary>One visit and its charge (or the reason there is none).</summary>
public sealed record StorageBillLine(StayToBill Stay, StorageChargeResult Result);

/// <summary>Sum of the rounded vehicle amounts of one customer in one currency.</summary>
public sealed record CustomerTotal(int CustomerId, string Currency, decimal Amount, int VehicleCount);

/// <summary>The outcome of <see cref="StorageBilling.Bill"/>.</summary>
public sealed class StorageBill
{
    internal StorageBill(DateOnly asOfDate, IReadOnlyList<StorageBillLine> lines, IReadOnlyList<CustomerTotal> totals)
    {
        AsOfDate = asOfDate;
        Lines = lines;
        Totals = totals;
    }

    public DateOnly AsOfDate { get; }

    /// <summary>Visits with a local gate-in date on or before the as-of date, ordered by gate-in, then vehicle id.</summary>
    public IReadOnlyList<StorageBillLine> Lines { get; }

    /// <summary>Per customer and currency, ordered by customer id, then currency. Lines with an error are not in any total.</summary>
    public IReadOnlyList<CustomerTotal> Totals { get; }

    /// <summary>Lines that could not be calculated (and are missing from the totals).</summary>
    public int ErrorCount => Lines.Count(l => !l.Result.IsValid);
}

/// <summary>
/// Storage bill of many visits as of one date, with totals per customer and currency.
/// Pure: no storage, no clock. Nothing is stored; call it again to recalculate.
/// </summary>
public static class StorageBilling
{
    public static StorageBill Bill(IEnumerable<StayToBill> stays, DateOnly asOfDate, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(stays);
        ArgumentNullException.ThrowIfNull(timeZone);

        var lines = stays
            .Where(s => TerminalCalendar.ToLocalDate(s.GateInAt, timeZone) <= asOfDate)
            .OrderBy(s => s.GateInAt)
            .ThenBy(s => s.VehicleId)
            .Select(s => new StorageBillLine(
                s,
                StorageCalculator.Calculate(s.GateInAt, s.GateOutAt, asOfDate, timeZone, s.FreeDays, s.DailyRate)))
            .ToList();

        var totals = lines
            .Where(l => l.Result.IsValid)
            .GroupBy(l => (l.Stay.CustomerId, l.Stay.Currency))
            .OrderBy(g => g.Key.CustomerId)
            .ThenBy(g => g.Key.Currency, StringComparer.Ordinal)
            .Select(g => new CustomerTotal(
                g.Key.CustomerId,
                g.Key.Currency,
                g.Sum(l => l.Result.Charge!.Amount),
                g.Count()))
            .ToList();

        return new StorageBill(asOfDate, lines, totals);
    }
}
