using System.Diagnostics.CodeAnalysis;

namespace YardTrack.Domain.Billing;

/// <summary>The storage charge of one vehicle visit. All dates are terminal-local.</summary>
/// <param name="GateInDate">Day 1.</param>
/// <param name="EndDate">The gate-out date if gated out on or before the as-of date, otherwise the as-of date. Counted.</param>
/// <param name="IsGatedOut">Gated out on or before the as-of date.</param>
/// <param name="Days">EndDate - GateInDate + 1.</param>
/// <param name="FreeDays">From the tariff.</param>
/// <param name="ChargeableDays">Days - FreeDays, never below 0.</param>
/// <param name="DailyRate">From the tariff.</param>
/// <param name="Amount">ChargeableDays x DailyRate, rounded once to 2 decimals, half away from zero.</param>
public sealed record StorageCharge(
    DateOnly GateInDate,
    DateOnly EndDate,
    bool IsGatedOut,
    int Days,
    int FreeDays,
    int ChargeableDays,
    decimal DailyRate,
    decimal Amount);

/// <summary>Outcome of <see cref="StorageCalculator.Calculate(DateOnly, DateOnly?, DateOnly, int, decimal)"/>: a charge or the reason there is none.</summary>
public sealed class StorageChargeResult
{
    private StorageChargeResult(StorageCharge? charge, BillingError? error)
    {
        Charge = charge;
        Error = error;
    }

    [MemberNotNullWhen(true, nameof(Charge))]
    [MemberNotNullWhen(false, nameof(Error))]
    public bool IsValid => Charge is not null;

    public StorageCharge? Charge { get; }

    public BillingError? Error { get; }

    internal static StorageChargeResult Success(StorageCharge charge) => new(charge, null);

    internal static StorageChargeResult Failure(BillingError error) => new(null, error);
}
