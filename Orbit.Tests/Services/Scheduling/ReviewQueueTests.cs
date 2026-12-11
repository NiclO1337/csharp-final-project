using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class ReviewQueueTests
{
    // R12 settings: rounds of 5, a last round of 1–2 joins the one before
    private readonly ReviewQueue _queue = new(roundSize: 5, mergeRemainderUpTo: 2);

    [Theory]
    [InlineData(15, 10, 3, 3)]   // R12 example: 5 left of the goal, but only 3 due
    [InlineData(15, 10, 20, 5)]  // 5 left of the goal
    [InlineData(15, 15, 20, 0)]  // goal reached: mission complete
    [InlineData(15, 18, 20, 0)]  // more answered than the goal (never negative)
    [InlineData(15, 0, 0, 0)]    // nothing due
    public void RemainingToday_GoalAnsweredAndDue_ReturnsRemaining(int goal, int answered, int due, int expected)
    {
        Assert.Equal(expected, ReviewQueue.RemainingToday(goal, answered, due));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(15, -1, 0)]
    [InlineData(15, 0, -1)]
    public void RemainingToday_InvalidInput_Throws(int goal, int answered, int due)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ReviewQueue.RemainingToday(goal, answered, due));
    }

    public static TheoryData<int, int[]> RoundSequences => new()
    {
        { 7, [7] },           // R12 example: 7 or fewer → one round
        { 6, [6] },
        { 12, [5, 7] },       // R12 example
        { 15, [5, 5, 5] },    // R12 example
        { 8, [5, 3] },        // a last round of 3 is not merged
        { 3, [3] },
        { 0, [] },
    };

    [Theory]
    [MemberData(nameof(RoundSequences))]
    public void NextRoundSize_AnsweringRoundAfterRound_ProducesRoundSizes(int remaining, int[] expectedRounds)
    {
        var rounds = new List<int>();
        while (remaining > 0)
        {
            var round = _queue.NextRoundSize(remaining);
            rounds.Add(round);
            remaining -= round;
        }

        Assert.Equal(expectedRounds, rounds);
    }

    // R12: the mission's size fixes its rounds, so the place of the next card follows from the answered count
    [Theory]
    [InlineData(15, 0, 1, 1, 5)]    // the first card of the day
    [InlineData(15, 3, 1, 4, 5)]    // left after 3 answers: round 1 is finished first (cards 4 and 5)
    [InlineData(15, 5, 2, 1, 5)]    // round 2 starts after 5
    [InlineData(15, 14, 3, 5, 5)]   // the last card of 5, 5, 5
    [InlineData(12, 5, 2, 1, 7)]    // 12 → 5, 7: the last round takes the 2 extra cards
    [InlineData(12, 10, 2, 6, 7)]
    [InlineData(7, 0, 1, 1, 7)]     // 7 or fewer: one round
    [InlineData(8, 6, 2, 2, 3)]     // 8 → 5, 3 (a remainder of 3 is its own round)
    [InlineData(1, 0, 1, 1, 1)]
    public void PositionInMission_AnsweredSoFar_GivesRoundCardAndSize(
        int missionSize, int answered, int expectedRound, int expectedCard, int expectedSize)
    {
        var position = _queue.PositionInMission(missionSize, answered);

        Assert.Equal(new RoundPosition(expectedRound, expectedCard, expectedSize), position);
    }

    [Fact]
    public void PositionInMission_HalfwayThroughRound_CardsLeftFinishTheRound()
    {
        Assert.Equal(2, _queue.PositionInMission(missionSize: 15, answered: 3).CardsLeft);
    }

    [Theory]
    [InlineData(0, 0)]     // no mission
    [InlineData(15, -1)]
    [InlineData(15, 15)]   // complete: there is no next card
    public void PositionInMission_InvalidInput_Throws(int missionSize, int answered)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _queue.PositionInMission(missionSize, answered));
    }

    [Fact]
    public void NextRoundSize_NegativeRemaining_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _queue.NextRoundSize(-1));
    }

    // Given in mixed order on purpose; the expected order follows R13
    private static readonly DueCard[] _dueCards =
    [
        new(Id: 1, Box: 2, IsRelearning: false, NextReviewDate: new DateOnly(2026, 12, 1)),
        new(Id: 2, Box: 3, IsRelearning: true, NextReviewDate: new DateOnly(2026, 12, 3)),
        new(Id: 3, Box: 0, IsRelearning: false, NextReviewDate: new DateOnly(2026, 12, 2)),
        new(Id: 5, Box: 0, IsRelearning: false, NextReviewDate: new DateOnly(2026, 11, 30)),
        new(Id: 4, Box: 0, IsRelearning: false, NextReviewDate: new DateOnly(2026, 11, 30)),
        new(Id: 6, Box: 1, IsRelearning: true, NextReviewDate: new DateOnly(2026, 12, 3)),
    ];

    [Fact]
    public void PickInPriorityOrder_MixedDueCards_RelearningThenLowestBoxThenOldestDateThenLowestId()
    {
        var ids = ReviewQueue.PickInPriorityOrder(_dueCards, count: 6);

        // Relearning: 6 (box 1), 2 (box 3) · box 0: 4 and 5 (30 Nov, lowest id first), 3 (2 Dec) · box 2: 1
        Assert.Equal([6, 2, 4, 5, 3, 1], ids);
    }

    [Fact]
    public void PickInPriorityOrder_CountSmallerThanDueCards_ReturnsFirstInOrder()
    {
        Assert.Equal([6, 2, 4], ReviewQueue.PickInPriorityOrder(_dueCards, count: 3));
    }

    [Fact]
    public void PickInPriorityOrder_CountLargerThanDueCards_ReturnsAll()
    {
        Assert.Equal(6, ReviewQueue.PickInPriorityOrder(_dueCards, count: 10).Count);
    }

    [Fact]
    public void PickInPriorityOrder_NoDueCards_ReturnsEmpty()
    {
        Assert.Empty(ReviewQueue.PickInPriorityOrder([], count: 5));
    }

    [Theory]
    [InlineData(0, 2)]
    [InlineData(5, -1)]
    public void Constructor_InvalidSettings_Throws(int roundSize, int mergeRemainderUpTo)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ReviewQueue(roundSize, mergeRemainderUpTo));
    }
}
