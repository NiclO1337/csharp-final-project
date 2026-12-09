using Orbit.Options;
using Orbit.Services.Scheduling;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class HowItWorksViewModelTests
{
    // The values from the rules (R1, R7, R9, R12, R16, §11), as in appsettings.json
    private static HowItWorksViewModel FromRuleSettings()
    {
        var scheduler = new SchedulerOptions
        {
            IntervalsInDays = [1, 3, 7, 14, 30, 90],
            ReactivateBox = 2,
            RoundSize = 5,
            PracticeRoundSize = 10,
            MinDailyGoal = 10,
            MaxDailyGoal = 50,
            ReviewsPerNewCard = 10,
            AddRateWindowDays = 14,
        };
        var time = new TimeOptions { TimeZoneId = "Europe/Stockholm", DayStartHour = 4 };
        var goalCalculator = new DailyGoalCalculator(
            minGoal: 10, maxGoal: 50, addRateWindowDays: 14, roundSize: 5, reviewsPerNewCard: 10);

        return HowItWorksViewModel.FromSettings(scheduler, time, goalCalculator);
    }

    // Only what FromSettings converts; values it just copies through are not worth testing
    [Fact]
    public void FromSettings_RuleSettings_ConvertsNumbersToWords()
    {
        var model = FromRuleSettings();

        Assert.Equal(6, model.Orbits.Count);
        Assert.Equal(new OrbitInterval(3, IntervalUnit.Month), model.Orbits[^1]);   // 90 days
        Assert.Equal(new OrbitInterval(2, IntervalUnit.Week), model.AddRateWindow); // 14 days: "the last 2 weeks"
        Assert.Equal(new TimeOnly(4, 0), model.DayStart);                          // hour 4: "04:00"
    }

    [Fact]
    public void FromSettings_RuleIntervals_MasteryTakesAboutFiveMonths()
    {
        // 1 + 3 + 7 + 14 + 30 + 90 = 145 days ≈ 4.8 months → "about 5 months"
        Assert.Equal(5, FromRuleSettings().MonthsToMastery);
    }

    [Theory]
    [InlineData(1, 10)]
    [InlineData(2, 20)]
    [InlineData(3, 30)]
    [InlineData(5, 50)]
    [InlineData(8, 50)]   // never above the largest mission
    public void ReviewsPerDayFor_CardsAddedPerDay_IsTenEachUpToTheMaximum(int cardsPerDay, int expected)
    {
        Assert.Equal(expected, FromRuleSettings().ReviewsPerDayFor(cardsPerDay));
    }

    [Fact]
    public void CardsPerDayAtMaximum_RuleSettings_IsFive()
    {
        // 5 cards a day × 10 reviews each fills the largest mission of 50
        Assert.Equal(5, FromRuleSettings().CardsPerDayAtMaximum);
    }
}
