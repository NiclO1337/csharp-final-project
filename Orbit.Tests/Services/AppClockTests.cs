using Microsoft.Extensions.Time.Testing;
using Orbit.Options;
using Orbit.Services;
// Alias: inside Orbit.*, the name "Options" means our Orbit.Options namespace, not the Options class
using OptionsFactory = Microsoft.Extensions.Options.Options;

namespace Orbit.Tests.Services;

public class AppClockTests
{
    private static readonly TimeOptions _stockholmOptions = new() { TimeZoneId = "Europe/Stockholm", DayStartHour = 4 };

    [Fact]
    public void UtcNow_FakeTime_ReturnsTimeProviderInstant()
    {
        var now = new DateTimeOffset(2026, 12, 2, 10, 15, 0, TimeSpan.Zero);
        var clock = new AppClock(new FakeTimeProvider(now), OptionsFactory.Create(_stockholmOptions));

        Assert.Equal(now, clock.UtcNow);
    }

    [Fact]
    public void Today_TimeMovesPastDayStart_ReturnsNextAppDay()
    {
        // 02:59 UTC = 03:59 in Stockholm (winter time)
        var timeProvider = new FakeTimeProvider(new DateTimeOffset(2026, 12, 2, 2, 59, 0, TimeSpan.Zero));
        var clock = new AppClock(timeProvider, OptionsFactory.Create(_stockholmOptions));

        var before = clock.Today;
        timeProvider.Advance(TimeSpan.FromMinutes(1));
        var after = clock.Today;

        Assert.Equal(new DateOnly(2026, 12, 1), before);
        Assert.Equal(new DateOnly(2026, 12, 2), after);
    }

    [Fact]
    public void StartOf_AppDay_ReturnsDayStartHourInConfiguredTimeZone()
    {
        var clock = new AppClock(new FakeTimeProvider(), OptionsFactory.Create(_stockholmOptions));

        // 04:00 in Stockholm (winter time) = 03:00 UTC
        Assert.Equal(new DateTimeOffset(2026, 12, 2, 3, 0, 0, TimeSpan.Zero), clock.StartOf(new DateOnly(2026, 12, 2)));
    }
}
