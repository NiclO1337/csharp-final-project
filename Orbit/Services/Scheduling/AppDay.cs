namespace Orbit.Services.Scheduling;

/// <summary>
/// Converts an instant to an app day: a calendar date in the app's time zone
/// that starts at <c>dayStartHour</c> local time instead of midnight.
/// </summary>
public static class AppDay
{
    public static DateOnly FromInstant(DateTimeOffset instant, TimeZoneInfo timeZone, int dayStartHour)
    {
        var localTime = TimeZoneInfo.ConvertTime(instant, timeZone).DateTime;

        // Shifting the local wall-clock time back by the start hour makes 00:00–03:59 count as the
        // previous day. DST changes happen before 04:00, so the day boundary is always 04:00 local time.
        return DateOnly.FromDateTime(localTime.AddHours(-dayStartHour));
    }

    /// <summary>The instant an app day starts: <c>dayStartHour</c> local time on that date, in UTC.</summary>
    public static DateTimeOffset StartInstant(DateOnly appDay, TimeZoneInfo timeZone, int dayStartHour)
    {
        // A wall-clock time without a zone; ConvertTimeToUtc reads it as local time in timeZone.
        // 04:00 always exists in Stockholm: the DST changes happen at 02:00–03:00
        var localStart = appDay.ToDateTime(new TimeOnly(dayStartHour, 0));

        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(localStart, timeZone));
    }
}
