namespace Orbit.Services.Scheduling;

/// <summary>
/// R9: today's goal follows how fast the user adds cards, in whole rounds, between a minimum and
/// a maximum. R15: how many new cards bonus rounds may introduce per day. Pure.
/// </summary>
public sealed class DailyGoalCalculator
{
    private readonly int _minGoal;
    private readonly int _maxGoal;
    private readonly int _addRateWindowDays;
    private readonly int _roundSize;
    private readonly int _reviewsPerNewCard;

    /// <param name="minGoal">The smallest goal, for example 10.</param>
    /// <param name="maxGoal">The largest goal, for example 50.</param>
    /// <param name="addRateWindowDays">The add rate always divides by this many days, for example 14.</param>
    /// <param name="roundSize">Cards per round, for example 5. The goal is a whole number of rounds.</param>
    /// <param name="reviewsPerNewCard">About how many reviews per day each new card per day costs, for example 10.</param>
    public DailyGoalCalculator(int minGoal, int maxGoal, int addRateWindowDays, int roundSize, int reviewsPerNewCard)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(minGoal, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(maxGoal, minGoal);
        ArgumentOutOfRangeException.ThrowIfLessThan(addRateWindowDays, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(roundSize, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(reviewsPerNewCard, 1);

        _minGoal = minGoal;
        _maxGoal = maxGoal;
        _addRateWindowDays = addRateWindowDays;
        _roundSize = roundSize;
        _reviewsPerNewCard = reviewsPerNewCard;
    }

    /// <summary>R9: how many app days (today included) the cards added are counted over.</summary>
    public int AddRateWindowDays => _addRateWindowDays;

    /// <summary>R9: the goal from the number of cards added in the last <c>addRateWindowDays</c> app days.</summary>
    public int CalculateGoal(int cardsAddedInWindow)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(cardsAddedInWindow);

        var addRate = (double)cardsAddedInWindow / _addRateWindowDays;
        var rounds = (int)Math.Round(addRate * _reviewsPerNewCard / _roundSize, MidpointRounding.AwayFromZero);

        return Math.Clamp(rounds * _roundSize, _minGoal, _maxGoal);
    }

    /// <summary>R15: new cards bonus rounds may introduce per day: half the goal in whole rounds, at least one round.</summary>
    public int BonusNewCardLimit(int goal)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(goal, 1);

        var wholeRounds = goal / 2 / _roundSize;

        return Math.Max(1, wholeRounds) * _roundSize;
    }
}
