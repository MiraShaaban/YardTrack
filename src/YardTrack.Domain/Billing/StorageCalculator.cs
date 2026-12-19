namespace YardTrack.Domain.Billing;

/// <summary>
/// Storage charge of one vehicle visit. Pure: no storage, no clock.
/// Gate-in day is day 1, the end day counts, any part of a day is a full day.
/// </summary>
public static class StorageCalculator
{
    /// <summary>Calculates on terminal-local dates.</summary>
    /// <param name="gateInDate">Local gate-in date.</param>
    /// <param name="gateOutDate">Local gate-out date; null while the vehicle is in the terminal.</param>
    /// <param name="asOfDate">Bill as of this local date. A gate-out after it is ignored.</param>
    /// <param name="freeDays">Tariff free days, 0 or more.</param>
    /// <param name="dailyRate">Tariff rate per chargeable day, 0 or more.</param>
    public static StorageChargeResult Calculate(
        DateOnly gateInDate,
        DateOnly? gateOutDate,
        DateOnly asOfDate,
        int freeDays,
        decimal dailyRate)
    {
        if (freeDays < 0)
        {
            return StorageChargeResult.Failure(BillingError.NegativeFreeDays);
        }

        if (dailyRate < 0)
        {
            return StorageChargeResult.Failure(BillingError.NegativeDailyRate);
        }

        var isGatedOut = gateOutDate is { } gateOut && gateOut <= asOfDate;
        var endDate = isGatedOut ? gateOutDate!.Value : asOfDate;

        if (endDate < gateInDate)
        {
            return StorageChargeResult.Failure(BillingError.EndBeforeGateIn);
        }

        var days = endDate.DayNumber - gateInDate.DayNumber + 1;
        var chargeableDays = Math.Max(0, days - freeDays);
        var amount = Math.Round(chargeableDays * dailyRate, 2, MidpointRounding.AwayFromZero);

        return StorageChargeResult.Success(
            new StorageCharge(gateInDate, endDate, isGatedOut, days, freeDays, chargeableDays, dailyRate, amount));
    }

    /// <summary>Converts the stored instants to the terminal's local dates, then calculates.</summary>
    public static StorageChargeResult Calculate(
        DateTimeOffset gateInAt,
        DateTimeOffset? gateOutAt,
        DateOnly asOfDate,
        TimeZoneInfo timeZone,
        int freeDays,
        decimal dailyRate)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        var gateInDate = TerminalCalendar.ToLocalDate(gateInAt, timeZone);
        DateOnly? gateOutDate = gateOutAt is { } gateOut ? TerminalCalendar.ToLocalDate(gateOut, timeZone) : null;

        return Calculate(gateInDate, gateOutDate, asOfDate, freeDays, dailyRate);
    }
}
