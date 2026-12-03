using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class DailyGoalCalculatorTests
{
    // R9 settings: goal 10–50, add rate over 14 days, rounds of 5, about 10 reviews per new card
    private readonly DailyGoalCalculator _calculator =
        new(minGoal: 10, maxGoal: 50, addRateWindowDays: 14, roundSize: 5, reviewsPerNewCard: 10);

    [Theory]
    [InlineData(0, 10)]     // nothing added → the minimum
    [InlineData(3, 10)]     // R9 example: 0.21 a day → 0 rounds → minimum
    [InlineData(24, 15)]    // R9 example: 1.71 a day → 3 rounds
    [InlineData(42, 30)]    // R9 example: 3 a day → 6 rounds
    [InlineData(140, 50)]   // R9 example: 10 a day → 100 → maximum
    [InlineData(17, 10)]    // 1.21 a day → 2.43 → 2 rounds → 10
    [InlineData(18, 15)]    // 1.29 a day → 2.57 → 3 rounds → 15
    [InlineData(1000, 50)]  // never above the maximum
    public void CalculateGoal_CardsAddedInFourteenDays_ReturnsGoal(int cardsAdded, int expectedGoal)
    {
        Assert.Equal(expectedGoal, _calculator.CalculateGoal(cardsAdded));
    }

    [Fact]
    public void CalculateGoal_NegativeCount_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _calculator.CalculateGoal(-1));
    }

    [Theory]
    [InlineData(10, 5)]
    [InlineData(15, 5)]    // half is 7.5 → one whole round
    [InlineData(20, 10)]
    [InlineData(25, 10)]   // half is 12.5 → two whole rounds
    [InlineData(30, 15)]
    [InlineData(50, 25)]
    [InlineData(5, 5)]     // always at least one round
    public void BonusNewCardLimit_Goal_ReturnsHalfInWholeRounds(int goal, int expectedLimit)
    {
        Assert.Equal(expectedLimit, _calculator.BonusNewCardLimit(goal));
    }

    [Fact]
    public void BonusNewCardLimit_GoalBelowOne_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _calculator.BonusNewCardLimit(0));
    }

    [Theory]
    [InlineData(0, 50, 14, 5, 10)]   // minimum goal below 1
    [InlineData(10, 9, 14, 5, 10)]   // maximum below minimum
    [InlineData(10, 50, 0, 5, 10)]   // no days in the window
    [InlineData(10, 50, 14, 0, 10)]  // empty rounds
    [InlineData(10, 50, 14, 5, 0)]   // no reviews per card
    public void Constructor_InvalidSettings_Throws(int minGoal, int maxGoal, int windowDays, int roundSize, int reviewsPerNewCard)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => new DailyGoalCalculator(minGoal, maxGoal, windowDays, roundSize, reviewsPerNewCard));
    }
}
