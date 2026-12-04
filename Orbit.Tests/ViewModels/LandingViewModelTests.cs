using Orbit.Options;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class LandingViewModelTests
{
    [Fact]
    public void FromSettings_RuleIntervalsAndRoundSize_ArePassedOnInWords()
    {
        var settings = new SchedulerOptions { IntervalsInDays = [1, 3, 7, 14, 30, 90], RoundSize = 5 };

        var model = LandingViewModel.FromSettings(settings);

        OrbitInterval[] expected =
        [
            new(1, IntervalUnit.Day), new(3, IntervalUnit.Day), new(1, IntervalUnit.Week),
            new(2, IntervalUnit.Week), new(1, IntervalUnit.Month), new(3, IntervalUnit.Month),
        ];
        Assert.Equal(expected, model.Orbits);
        Assert.Equal(5, model.RoundSize);
    }

    [Fact]
    public void FromSettings_MissingRoundSize_Throws()
    {
        var settings = new SchedulerOptions { IntervalsInDays = [1, 3], RoundSize = null };

        Assert.Throws<InvalidOperationException>(() => LandingViewModel.FromSettings(settings));
    }
}
