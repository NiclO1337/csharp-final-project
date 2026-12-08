namespace Orbit.Services;

/// <summary>Where the user is in today's mission (R12).</summary>
/// <param name="Goal">Today's mission from the daily plan (R11).</param>
/// <param name="AnsweredToday">Answers given today in Today mode (bonus rounds and practice don't count).</param>
/// <param name="Remaining">Cards left in the mission: never more than the cards that are due.</param>
public sealed record StudyProgress(int Goal, int AnsweredToday, int Remaining)
{
    public bool IsMissionComplete => Remaining == 0;
}
