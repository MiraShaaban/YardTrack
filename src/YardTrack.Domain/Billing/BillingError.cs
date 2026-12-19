namespace YardTrack.Domain.Billing;

/// <summary>Why a storage charge could not be calculated. When several rules fail, the first one in this order is reported.</summary>
public enum BillingError
{
    /// <summary>The tariff's free days are below 0.</summary>
    NegativeFreeDays,

    /// <summary>The tariff's daily rate is below 0.</summary>
    NegativeDailyRate,

    /// <summary>The end date (gate-out date, or the as-of date) is before the gate-in date.</summary>
    EndBeforeGateIn,
}
