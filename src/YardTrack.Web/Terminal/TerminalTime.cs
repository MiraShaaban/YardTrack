using System.Globalization;
using YardTrack.Domain.Billing;

namespace YardTrack.Web.Terminal;

/// <summary>The terminal's time zone: shows stored instants in local time and gives today's local date.</summary>
public sealed class TerminalTime
{
    public TerminalTime(TerminalOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZone))
        {
            throw new InvalidOperationException(
                $"Configuration '{TerminalOptions.SectionName}:TimeZone' is missing. Set it to an IANA time zone, for example \"Asia/Beirut\".");
        }

        try
        {
            TimeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException(
                $"Configuration '{TerminalOptions.SectionName}:TimeZone' is '{options.TimeZone}', which is not a known time zone.", ex);
        }
    }

    /// <summary>The terminal's time zone, for Domain rules that count local calendar days.</summary>
    public TimeZoneInfo TimeZone { get; }

    /// <summary>Today's date at the terminal.</summary>
    public DateOnly Today(TimeProvider clock) => TerminalCalendar.ToLocalDate(clock.GetUtcNow(), TimeZone);

    public string Format(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, TimeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);

    public static string Format(DateOnly date) => date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
}
