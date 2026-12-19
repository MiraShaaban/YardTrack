using System.Globalization;

namespace YardTrack.Web.Terminal;

/// <summary>Shows stored instants in the terminal's local time. Display only, for now.</summary>
public sealed class TerminalTime
{
    private readonly TimeZoneInfo _timeZone;

    public TerminalTime(TerminalOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.TimeZone))
        {
            throw new InvalidOperationException(
                $"Configuration '{TerminalOptions.SectionName}:TimeZone' is missing. Set it to an IANA time zone, for example \"Asia/Beirut\".");
        }

        try
        {
            _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.TimeZone);
        }
        catch (TimeZoneNotFoundException ex)
        {
            throw new InvalidOperationException(
                $"Configuration '{TerminalOptions.SectionName}:TimeZone' is '{options.TimeZone}', which is not a known time zone.", ex);
        }
    }

    public string Format(DateTimeOffset instant) =>
        TimeZoneInfo.ConvertTime(instant, _timeZone).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture);
}
