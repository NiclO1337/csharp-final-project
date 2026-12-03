using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class DailyPlannerTests
{
    [Theory]
    [InlineData(30, 12, 40, 18)]  // room for 18 under the goal, plenty waiting
    [InlineData(30, 12, 5, 5)]    // only 5 waiting
    [InlineData(30, 30, 40, 0)]   // reviews fill the goal exactly
    [InlineData(10, 25, 40, 0)]   // more due than the goal: no new cards, the rest rolls over (R14)
    [InlineData(10, 0, 0, 0)]     // nothing due, nothing waiting
    [InlineData(10, 0, 40, 10)]   // a fresh start fills the whole goal with new cards
    public void NewCardsToIntroduce_GoalDueAndWaiting_ReturnsNewCards(int goal, int due, int waiting, int expected)
    {
        Assert.Equal(expected, DailyPlanner.NewCardsToIntroduce(goal, due, waiting));
    }

    [Theory]
    [InlineData(0, 0, 0)]
    [InlineData(10, -1, 0)]
    [InlineData(10, 0, -1)]
    public void NewCardsToIntroduce_InvalidInput_Throws(int goal, int due, int waiting)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => DailyPlanner.NewCardsToIntroduce(goal, due, waiting));
    }
}
