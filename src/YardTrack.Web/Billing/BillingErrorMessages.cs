using YardTrack.Domain.Billing;

namespace YardTrack.Web.Billing;

/// <summary>
/// Human messages for <see cref="BillingError"/>. Every enum value has a message; a new value
/// without one throws, so it is noticed at once.
/// </summary>
public static class BillingErrorMessages
{
    /// <param name="result">A failed result.</param>
    public static string For(StorageChargeResult result)
    {
        if (result.IsValid)
        {
            throw new ArgumentException("The result is valid; there is no error to show.", nameof(result));
        }

        return For(result.Error.Value);
    }

    public static string For(BillingError error) => error switch
    {
        BillingError.NegativeFreeDays => "The customer's tariff has negative free days. Fix the tariff.",
        BillingError.NegativeDailyRate => "The customer's tariff has a negative daily rate. Fix the tariff.",
        BillingError.EndBeforeGateIn => "Gate-out is before gate-in. Check the gate times.",
        _ => throw new ArgumentOutOfRangeException(nameof(error), error, "No message for this billing error."),
    };
}
