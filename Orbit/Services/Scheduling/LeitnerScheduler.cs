namespace Orbit.Services.Scheduling;

/// <summary>
/// The modified Leitner rules (R1–R8 in docs/PROJECT_CONTEXT.md §5). Pure: "today" and the fuzz
/// factor are passed in, and the intervals come from configuration.
/// </summary>
public sealed class LeitnerScheduler
{
    private const int RelearningDelayDays = 1;

    private readonly int[] _intervalsInDays;
    private readonly int _reactivateBox;
    private readonly IntervalFuzzer _fuzzer;

    /// <param name="intervalsInDays">Days until the next review for each box (R1), for example 1, 3, 7, 14, 30, 90.</param>
    /// <param name="reactivateBox">The box a card goes back to when it is re-activated (R7).</param>
    /// <param name="fuzzer">Spreads out the longer intervals (R8).</param>
    public LeitnerScheduler(IReadOnlyList<int> intervalsInDays, int reactivateBox, IntervalFuzzer fuzzer)
    {
        if (intervalsInDays.Count == 0 || intervalsInDays.Any(days => days < 1))
        {
            throw new ArgumentException("Every box needs an interval of at least 1 day.", nameof(intervalsInDays));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(reactivateBox);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(reactivateBox, intervalsInDays.Count);

        _intervalsInDays = [.. intervalsInDays];
        _reactivateBox = reactivateBox;
        _fuzzer = fuzzer;
    }

    private int LastBox => _intervalsInDays.Length - 1;

    /// <summary>Applies one answer in a normal review (Today or bonus round) and returns the new schedule.</summary>
    /// <param name="fuzzFactor">From <see cref="IntervalFuzzer.FactorFrom"/>; 1.0 means no fuzz.</param>
    public CardSchedule ApplyAnswer(CardSchedule current, bool isCorrect, DateOnly today, double fuzzFactor)
    {
        if (current.IsArchived)
        {
            // Free practice (R16) never changes a card, so an archived card must never get here
            throw new ArgumentException("An archived card can't be reviewed.", nameof(current));
        }

        ArgumentOutOfRangeException.ThrowIfNegative(current.Box);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(current.Box, LastBox);

        if (!isCorrect)
        {
            // R4 and R6: down one box (never below 0), back tomorrow
            return current with
            {
                Box = Math.Max(0, current.Box - 1),
                IsRelearning = true,
                NextReviewDate = today.AddDays(RelearningDelayDays),
            };
        }

        if (current.IsRelearning)
        {
            // R5: stay in the (already lowered) box and wait its interval
            return current with
            {
                IsRelearning = false,
                NextReviewDate = today.AddDays(_fuzzer.Fuzz(_intervalsInDays[current.Box], fuzzFactor)),
            };
        }

        if (current.Box == LastBox)
        {
            // R3: mastered
            return current with { IsArchived = true, NextReviewDate = null };
        }

        // R2: up one box and wait the new box's interval
        var nextBox = current.Box + 1;
        return current with
        {
            Box = nextBox,
            NextReviewDate = today.AddDays(_fuzzer.Fuzz(_intervalsInDays[nextBox], fuzzFactor)),
        };
    }

    /// <summary>R7: brings a mastered card back from the Constellation, relearning and due tomorrow.</summary>
    public CardSchedule Reactivate(CardSchedule current, DateOnly today)
    {
        if (!current.IsArchived)
        {
            throw new ArgumentException("Only an archived card can be re-activated.", nameof(current));
        }

        return new CardSchedule(
            Box: _reactivateBox,
            IsRelearning: true,
            NextReviewDate: today.AddDays(RelearningDelayDays),
            IsArchived: false);
    }
}
