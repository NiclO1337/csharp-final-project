using System.Globalization;
using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class AppDayTests
{
    private const int DayStartHour = 4;
    private static readonly TimeZoneInfo _stockholm = TimeZoneInfo.FindSystemTimeZoneById("Europe/Stockholm");

    // Instants are written in Stockholm local time with its UTC offset (+01:00 winter, +02:00 summer)
    [Theory]
    [InlineData("2026-12-02T03:59:00+01:00", "2026-12-01")] // one minute before the day starts
    [InlineData("2026-12-02T04:00:00+01:00", "2026-12-02")] // the day starts at 04:00
    [InlineData("2026-12-02T00:30:00+01:00", "2026-12-01")] // after midnight still counts as the day before
    [InlineData("2026-12-02T23:59:00+01:00", "2026-12-02")] // late evening is the same day
    [InlineData("2026-12-01T23:30:00+00:00", "2026-12-01")] // given in UTC: 00:30 Stockholm on 2 Dec
    [InlineData("2027-03-28T01:30:00+01:00", "2027-03-27")] // spring DST day, before clocks jump 02:00 → 03:00
    [InlineData("2027-03-28T03:59:00+02:00", "2027-03-27")] // spring DST day, summer time, before 04:00
    [InlineData("2027-03-28T04:00:00+02:00", "2027-03-28")] // spring DST day, day starts at 04:00 summer time
    [InlineData("2026-10-25T02:30:00+02:00", "2026-10-24")] // autumn DST day, first 02:30 (summer time)
    [InlineData("2026-10-25T02:30:00+01:00", "2026-10-24")] // autumn DST day, second 02:30 (winter time)
    [InlineData("2026-10-25T03:59:00+01:00", "2026-10-24")] // autumn DST day, before 04:00
    [InlineData("2026-10-25T04:00:00+01:00", "2026-10-25")] // autumn DST day, day starts at 04:00 winter time
    public void FromInstant_StockholmWithFourAmStart_ReturnsAppDay(string instant, string expectedDay)
    {
        var day = AppDay.FromInstant(
            DateTimeOffset.Parse(instant, CultureInfo.InvariantCulture), _stockholm, DayStartHour);

        Assert.Equal(DateOnly.Parse(expectedDay, CultureInfo.InvariantCulture), day);
    }

    [Fact]
    public void FromInstant_DayStartsAtMidnight_ReturnsCalendarDate()
    {
        var instant = new DateTimeOffset(2026, 12, 2, 0, 30, 0, TimeSpan.FromHours(1));

        var day = AppDay.FromInstant(instant, _stockholm, dayStartHour: 0);

        Assert.Equal(new DateOnly(2026, 12, 2), day);
    }
}
