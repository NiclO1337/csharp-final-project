using Microsoft.Extensions.Options;
using Orbit.Options;
using Orbit.Services.Scheduling;

namespace Orbit.Services;

public sealed class AppClock(TimeProvider timeProvider, IOptions<TimeOptions> options) : IClock
{
    private readonly TimeZoneInfo _timeZone = TimeZoneInfo.FindSystemTimeZoneById(options.Value.TimeZoneId);
    // Never null after startup validation; the throw only guards against skipping it
    private readonly int _dayStartHour = options.Value.DayStartHour
        ?? throw new InvalidOperationException($"{TimeOptions.SectionName}:{nameof(TimeOptions.DayStartHour)} is not set.");

    public DateTimeOffset UtcNow => timeProvider.GetUtcNow();

    public DateOnly Today => AppDay.FromInstant(UtcNow, _timeZone, _dayStartHour);

    public DateTimeOffset StartOf(DateOnly appDay) => AppDay.StartInstant(appDay, _timeZone, _dayStartHour);
}
