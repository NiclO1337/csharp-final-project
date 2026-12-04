namespace Orbit.Models;

/// <summary>
/// A user's plan for one app day (R11): the goal and the new cards introduced, fixed the first
/// time the user opens the dashboard or the study page that day, so they don't change during the day.
/// </summary>
public class DailyPlan
{
    public int Id { get; set; }

    /// <summary>The owner. Always set from the logged-in user, never from a request.</summary>
    public required string UserId { get; set; }

    public DateOnly AppDate { get; set; }

    /// <summary>Today's mission (R9), a snapshot.</summary>
    public int Goal { get; set; }

    public int NewCardsIntroduced { get; set; }

    /// <summary>New cards introduced in bonus rounds; counts toward the bonus limit (R15).</summary>
    public int ExtraNewIntroduced { get; set; }
}
