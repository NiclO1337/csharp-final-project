using Orbit.Options;
using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class StudyPageViewModelTests
{
    // R1: one interval per orbit, in words, for the feedback ("See you in 1 month")
    [Fact]
    public void From_RuleIntervals_GivesEveryOrbitItsIntervalInWords()
    {
        var model = StudyPageViewModel.From(StudyModes.Extra, new SchedulerOptions { IntervalsInDays = [1, 3, 7, 14, 30, 90] });

        Assert.Equal(StudyModes.Extra, model.Mode);
        Assert.Equal(
            [
                new OrbitInterval(1, IntervalUnit.Day),
                new OrbitInterval(3, IntervalUnit.Day),
                new OrbitInterval(1, IntervalUnit.Week),
                new OrbitInterval(2, IntervalUnit.Week),
                new OrbitInterval(1, IntervalUnit.Month),
                new OrbitInterval(3, IntervalUnit.Month),
            ],
            model.Orbits);
    }
}
