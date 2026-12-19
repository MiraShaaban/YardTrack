namespace YardTrack.Web.Terminal;

/// <summary>The "Terminal" section of appsettings.json.</summary>
public sealed class TerminalOptions
{
    public const string SectionName = "Terminal";

    /// <summary>IANA time zone id of the terminal, for example "Asia/Beirut".</summary>
    public string TimeZone { get; set; } = "";
}
