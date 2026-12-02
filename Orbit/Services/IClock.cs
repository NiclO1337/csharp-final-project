namespace Orbit.Services;

/// <summary>The one place the app reads the current time from.</summary>
public interface IClock
{
    /// <summary>The current instant (UTC). Use it for timestamps that are stored.</summary>
    DateTimeOffset UtcNow { get; }

    /// <summary>The current app day (time zone + day start hour from <see cref="Options.TimeOptions"/>).</summary>
    DateOnly Today { get; }
}
