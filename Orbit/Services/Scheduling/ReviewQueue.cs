namespace Orbit.Services.Scheduling;

/// <summary>
/// R12–R13: how many cards are left today, how big the next round is, and which due cards
/// come first. Pure.
/// </summary>
public sealed class ReviewQueue
{
    private readonly int _roundSize;
    private readonly int _mergeRemainderUpTo;

    /// <param name="roundSize">Cards per round, for example 5.</param>
    /// <param name="mergeRemainderUpTo">A last round this small joins the round before, for example 2 (so up to 7 come together).</param>
    public ReviewQueue(int roundSize, int mergeRemainderUpTo)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(roundSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(mergeRemainderUpTo);

        _roundSize = roundSize;
        _mergeRemainderUpTo = mergeRemainderUpTo;
    }

    /// <summary>
    /// R12: cards left in today's mission. Never more than the cards that are actually due;
    /// the mission is complete at 0.
    /// </summary>
    public static int RemainingToday(int goal, int answeredToday, int dueCount)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(goal, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(answeredToday);
        ArgumentOutOfRangeException.ThrowIfNegative(dueCount);

        return Math.Max(0, Math.Min(goal - answeredToday, dueCount));
    }

    /// <summary>R12: a full round, or everything that is left when the rest would be a tiny last round.</summary>
    public int NextRoundSize(int remaining)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(remaining);

        return remaining <= _roundSize + _mergeRemainderUpTo ? remaining : _roundSize;
    }

    /// <summary>
    /// R12: where the next card is in today's mission. The mission's size fixes its rounds (15 → 5, 5, 5; 12 → 5, 7),
    /// so the position follows from how many cards are answered, also after leaving the study page halfway through a
    /// round: that round is then finished first. Nothing has to be stored.
    /// </summary>
    /// <param name="missionSize">Cards in today's mission: answered today + remaining.</param>
    /// <param name="answered">Cards answered today; less than <paramref name="missionSize"/> (the mission isn't complete).</param>
    public RoundPosition PositionInMission(int missionSize, int answered)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(missionSize, 1);
        ArgumentOutOfRangeException.ThrowIfNegative(answered);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(answered, missionSize);

        var roundStart = 0;
        for (var roundNumber = 1; ; roundNumber++)
        {
            var roundSize = NextRoundSize(missionSize - roundStart);
            if (answered < roundStart + roundSize)
            {
                return new RoundPosition(roundNumber, answered - roundStart + 1, roundSize);
            }

            roundStart += roundSize;
        }
    }

    /// <summary>
    /// R13: the ids of the <paramref name="count"/> due cards that come first: relearning first,
    /// then the lowest box, then the oldest due date, then the lowest id.
    /// </summary>
    public static IReadOnlyList<int> PickInPriorityOrder(IEnumerable<DueCard> dueCards, int count)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(count);

        return
        [
            .. dueCards
                .OrderByDescending(card => card.IsRelearning)
                .ThenBy(card => card.Box)
                .ThenBy(card => card.NextReviewDate)
                .ThenBy(card => card.Id)
                .Take(count)
                .Select(card => card.Id),
        ];
    }
}
