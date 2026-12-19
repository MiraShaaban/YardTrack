using YardTrack.Domain.Billing;

namespace YardTrack.Domain.Tests.Billing;

public class TerminalCalendarTests
{
    // Beirut: UTC+2 in winter, UTC+3 in summer (daylight saving time).
    private static readonly TimeZoneInfo Beirut = TimeZoneInfo.FindSystemTimeZoneById("Asia/Beirut");

    private static DateTimeOffset Utc(int year, int month, int day, int hour, int minute) =>
        new(year, month, day, hour, minute, 0, TimeSpan.Zero);

    [Fact]
    public void Winter_2330Utc_IsNextDayInBeirut()
    {
        // 15 Jan 23:30 UTC = 16 Jan 01:30 Beirut
        Assert.Equal(new DateOnly(2027, 1, 16), TerminalCalendar.ToLocalDate(Utc(2027, 1, 15, 23, 30), Beirut));
    }

    [Fact]
    public void Summer_2330Utc_IsNextDayInBeirut()
    {
        // 15 Jul 23:30 UTC = 16 Jul 02:30 Beirut
        Assert.Equal(new DateOnly(2027, 7, 16), TerminalCalendar.ToLocalDate(Utc(2027, 7, 15, 23, 30), Beirut));
    }

    [Fact]
    public void Winter_2130Utc_IsSameDayInBeirut()
    {
        // 15 Jan 21:30 UTC = 15 Jan 23:30 Beirut (UTC+2)
        Assert.Equal(new DateOnly(2027, 1, 15), TerminalCalendar.ToLocalDate(Utc(2027, 1, 15, 21, 30), Beirut));
    }

    [Fact]
    public void Summer_2130Utc_IsNextDayInBeirut_BecauseOfDaylightSavingTime()
    {
        // 15 Jul 21:30 UTC = 16 Jul 00:30 Beirut (UTC+3). The same UTC time stays on the 15th in winter.
        Assert.Equal(new DateOnly(2027, 7, 16), TerminalCalendar.ToLocalDate(Utc(2027, 7, 15, 21, 30), Beirut));
    }

    [Fact]
    public void Winter_LastMinuteBeforeLocalMidnight_IsSameDay()
    {
        // 15 Jan 21:59 UTC = 23:59 Beirut; 22:00 UTC = 00:00 the next day.
        Assert.Equal(new DateOnly(2027, 1, 15), TerminalCalendar.ToLocalDate(Utc(2027, 1, 15, 21, 59), Beirut));
        Assert.Equal(new DateOnly(2027, 1, 16), TerminalCalendar.ToLocalDate(Utc(2027, 1, 15, 22, 0), Beirut));
    }

    [Fact]
    public void Summer_LastMinuteBeforeLocalMidnight_IsSameDay()
    {
        // 15 Jul 20:59 UTC = 23:59 Beirut; 21:00 UTC = 00:00 the next day.
        Assert.Equal(new DateOnly(2027, 7, 15), TerminalCalendar.ToLocalDate(Utc(2027, 7, 15, 20, 59), Beirut));
        Assert.Equal(new DateOnly(2027, 7, 16), TerminalCalendar.ToLocalDate(Utc(2027, 7, 15, 21, 0), Beirut));
    }

    [Fact]
    public void InstantWithAnotherOffset_IsConvertedFromTheInstant_NotItsOffset()
    {
        // 16 Jan 01:30 at +05:00 is 15 Jan 20:30 UTC = 15 Jan 22:30 Beirut.
        var instant = new DateTimeOffset(2027, 1, 16, 1, 30, 0, TimeSpan.FromHours(5));

        Assert.Equal(new DateOnly(2027, 1, 15), TerminalCalendar.ToLocalDate(instant, Beirut));
    }

    [Fact]
    public void NullTimeZone_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => TerminalCalendar.ToLocalDate(Utc(2027, 1, 15, 12, 0), null!));
    }
}
