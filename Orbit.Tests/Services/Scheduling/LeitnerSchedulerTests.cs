using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class LeitnerSchedulerTests
{
    // R1 intervals, the R7 re-activate box and the R8 fuzz settings, as in the rules
    private const int ReactivateBox = 2;
    private const double NoFuzz = 1.0;
    private static readonly int[] _intervals = [1, 3, 7, 14, 30, 90];
    private static readonly DateOnly _today = new(2026, 12, 4);

    private readonly LeitnerScheduler _scheduler =
        new(_intervals, ReactivateBox, new IntervalFuzzer(fuzzPercent: 10, minIntervalDays: 7));

    private static CardSchedule Scheduled(int box) => new(box, IsRelearning: false, _today, IsArchived: false);

    private static CardSchedule Relearning(int box) => new(box, IsRelearning: true, _today, IsArchived: false);

    private static CardSchedule Archived() => new(5, IsRelearning: false, NextReviewDate: null, IsArchived: true);

    [Theory]
    [InlineData(0, 1, 3)]
    [InlineData(1, 2, 7)]
    [InlineData(2, 3, 14)]
    [InlineData(3, 4, 30)]
    [InlineData(4, 5, 90)]
    public void ApplyAnswer_CorrectNormalReview_MovesUpAndWaitsNewBoxInterval(int box, int expectedBox, int expectedDays)
    {
        var result = _scheduler.ApplyAnswer(Scheduled(box), isCorrect: true, _today, NoFuzz);

        Assert.Equal(new CardSchedule(expectedBox, false, _today.AddDays(expectedDays), false), result);
    }

    [Fact]
    public void ApplyAnswer_R2Example_Box1CorrectOn4Dec_Box2Due11Dec()
    {
        var result = _scheduler.ApplyAnswer(Scheduled(1), isCorrect: true, new DateOnly(2026, 12, 4), NoFuzz);

        Assert.Equal(new CardSchedule(2, false, new DateOnly(2026, 12, 11), false), result);
    }

    [Theory]
    [InlineData(3, 0.93, 28)]  // R8 example: 30 × 0.93 = 27.9 → 28 days
    [InlineData(1, 0.9, 6)]    // 7 × 0.9 = 6.3 → 6 days
    [InlineData(4, 1.1, 99)]   // 90 × 1.1 = 99 days
    [InlineData(0, 1.1, 3)]    // 3 days is never fuzzed
    public void ApplyAnswer_CorrectWithFuzzFactor_FuzzesNewInterval(int box, double fuzzFactor, int expectedDays)
    {
        var result = _scheduler.ApplyAnswer(Scheduled(box), isCorrect: true, _today, fuzzFactor);

        Assert.Equal(_today.AddDays(expectedDays), result.NextReviewDate);
    }

    [Fact]
    public void ApplyAnswer_CorrectWhileRelearningWithFuzzFactor_FuzzesBoxInterval()
    {
        // Box 3 = 14 days; 14 × 1.1 = 15.4 → 15 days
        var result = _scheduler.ApplyAnswer(Relearning(3), isCorrect: true, _today, fuzzFactor: 1.1);

        Assert.Equal(_today.AddDays(15), result.NextReviewDate);
    }

    [Fact]
    public void ApplyAnswer_WrongWithFuzzFactor_StillDueTomorrow()
    {
        var result = _scheduler.ApplyAnswer(Scheduled(4), isCorrect: false, _today, fuzzFactor: 1.1);

        Assert.Equal(_today.AddDays(1), result.NextReviewDate);
    }

    [Fact]
    public void ApplyAnswer_CorrectInLastBox_ArchivesCard()
    {
        var result = _scheduler.ApplyAnswer(Scheduled(5), isCorrect: true, _today, NoFuzz);

        Assert.Equal(Archived(), result);
    }

    [Theory]
    [InlineData(0, 0)] // never below 0
    [InlineData(1, 0)]
    [InlineData(3, 2)]
    [InlineData(4, 3)]
    [InlineData(5, 4)]
    public void ApplyAnswer_WrongNormalReview_MovesDownRelearningDueTomorrow(int box, int expectedBox)
    {
        var result = _scheduler.ApplyAnswer(Scheduled(box), isCorrect: false, _today, NoFuzz);

        Assert.Equal(new CardSchedule(expectedBox, true, _today.AddDays(1), false), result);
    }

    [Fact]
    public void ApplyAnswer_R4Example_Box4WrongOn10Dec_Box3RelearningDue11Dec()
    {
        var result = _scheduler.ApplyAnswer(Scheduled(4), isCorrect: false, new DateOnly(2026, 12, 10), NoFuzz);

        Assert.Equal(new CardSchedule(3, true, new DateOnly(2026, 12, 11), false), result);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(2, 7)]
    [InlineData(3, 14)]
    public void ApplyAnswer_CorrectWhileRelearning_StaysInBoxAndWaitsItsInterval(int box, int expectedDays)
    {
        var result = _scheduler.ApplyAnswer(Relearning(box), isCorrect: true, _today, NoFuzz);

        Assert.Equal(new CardSchedule(box, false, _today.AddDays(expectedDays), false), result);
    }

    [Fact]
    public void ApplyAnswer_R5Example_Box3RelearningCorrectOn11Dec_Due25Dec()
    {
        var result = _scheduler.ApplyAnswer(Relearning(3), isCorrect: true, new DateOnly(2026, 12, 11), NoFuzz);

        Assert.Equal(new CardSchedule(3, false, new DateOnly(2026, 12, 25), false), result);
    }

    [Fact]
    public void ApplyAnswer_WrongAgainWhileRelearning_DropsOneBoxEachTime()
    {
        var firstWrong = _scheduler.ApplyAnswer(Scheduled(4), isCorrect: false, _today, NoFuzz);
        var secondWrong = _scheduler.ApplyAnswer(firstWrong, isCorrect: false, _today.AddDays(1), NoFuzz);
        var thirdWrong = _scheduler.ApplyAnswer(secondWrong, isCorrect: false, _today.AddDays(2), NoFuzz);

        Assert.Equal(new CardSchedule(3, true, _today.AddDays(1), false), firstWrong);
        Assert.Equal(new CardSchedule(2, true, _today.AddDays(2), false), secondWrong);
        Assert.Equal(new CardSchedule(1, true, _today.AddDays(3), false), thirdWrong);
    }

    [Fact]
    public void ApplyAnswer_ArchivedCard_Throws()
    {
        Assert.Throws<ArgumentException>(() => _scheduler.ApplyAnswer(Archived(), isCorrect: true, _today, NoFuzz));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(6)]
    public void ApplyAnswer_BoxOutOfRange_Throws(int box)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _scheduler.ApplyAnswer(Scheduled(box), isCorrect: true, _today, NoFuzz));
    }

    [Fact]
    public void Reactivate_ArchivedCard_Box2RelearningDueTomorrow()
    {
        var result = _scheduler.Reactivate(Archived(), _today);

        Assert.Equal(new CardSchedule(2, true, _today.AddDays(1), false), result);
    }

    [Fact]
    public void Reactivate_ThenCorrect_Waits7Days()
    {
        var reactivated = _scheduler.Reactivate(Archived(), _today);

        var result = _scheduler.ApplyAnswer(reactivated, isCorrect: true, _today.AddDays(1), NoFuzz);

        Assert.Equal(new CardSchedule(2, false, _today.AddDays(8), false), result);
    }

    [Fact]
    public void Reactivate_CardNotArchived_Throws()
    {
        Assert.Throws<ArgumentException>(() => _scheduler.Reactivate(Scheduled(3), _today));
    }

    [Fact]
    public void ApplyAnswer_ExampleTraceFromResearch_MatchesEveryStep()
    {
        // docs/science-research.md §3 "Example trace (fuzz ignored)". Day 0 = the day the card is introduced
        var day0 = _today;
        var card = new CardSchedule(0, false, day0.AddDays(1), false);
        (int Day, bool IsCorrect, int ExpectedBox, bool ExpectedRelearning, int ExpectedNextDay)[] steps =
        [
            (1, true, 1, false, 4),
            (4, true, 2, false, 11),
            (11, true, 3, false, 25),
            (25, false, 2, true, 26),
            (26, true, 2, false, 33),
            (33, true, 3, false, 47),
            (47, true, 4, false, 77),
            (77, true, 5, false, 167),
        ];

        foreach (var step in steps)
        {
            card = _scheduler.ApplyAnswer(card, step.IsCorrect, day0.AddDays(step.Day), NoFuzz);

            Assert.Equal(new CardSchedule(step.ExpectedBox, step.ExpectedRelearning, day0.AddDays(step.ExpectedNextDay), false), card);
        }

        var mastered = _scheduler.ApplyAnswer(card, isCorrect: true, day0.AddDays(167), NoFuzz);
        Assert.Equal(Archived(), mastered);
    }

    public static TheoryData<int[], int> InvalidSettings => new()
    {
        { [], 0 },          // no boxes
        { [1, 0, 7], 1 },   // an interval shorter than 1 day
        { [1, 3, 7], 3 },   // the re-activate box does not exist
        { [1, 3, 7], -1 },
    };

    [Theory]
    [MemberData(nameof(InvalidSettings))]
    public void Constructor_InvalidSettings_Throws(int[] intervals, int reactivateBox)
    {
        Assert.ThrowsAny<ArgumentException>(
            () => new LeitnerScheduler(intervals, reactivateBox, new IntervalFuzzer(10, 7)));
    }
}
