namespace YardTrack.Domain.Billing;

/// <summary>The terminal's local calendar. Storage days are counted on it, never in UTC or server time.</summary>
public static class TerminalCalendar
{
    /// <summary>
    /// The calendar date at the terminal when <paramref name="instant"/> happened.
    /// Daylight saving time is applied by <paramref name="timeZone"/>.
    /// </summary>
    public static DateOnly ToLocalDate(DateTimeOffset instant, TimeZoneInfo timeZone)
    {
        ArgumentNullException.ThrowIfNull(timeZone);

        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(instant, timeZone).DateTime);
    }
}
