namespace Orbit.Services.Scheduling;

/// <summary>R11: how many new cards today's plan introduces from the waiting room. Pure.</summary>
public static class DailyPlanner
{
    /// <summary>
    /// Fills the room left under the goal after the due reviews, as far as the waiting room allows.
    /// When reviews fill the goal, no new cards are introduced, so a backlog drains by itself (R14).
    /// </summary>
    public static int NewCardsToIntroduce(int goal, int dueCount, int waitingCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(goal, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(dueCount);
        ArgumentOutOfRangeException.ThrowIfNegative(waitingCount);

        var roomUnderGoal = Math.Max(0, goal - dueCount);

        return Math.Min(waitingCount, roomUnderGoal);
    }
}
