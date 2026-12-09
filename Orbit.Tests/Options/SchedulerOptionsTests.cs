using Microsoft.Extensions.Options;
using Orbit.Options;

namespace Orbit.Tests.Options;

public class SchedulerOptionsTests
{
    // The same validator that ValidateDataAnnotations() runs at startup
    private static readonly DataAnnotationValidateOptions<SchedulerOptions> _validator = new(name: null);

    private static SchedulerOptions ValidOptions() => new()
    {
        IntervalsInDays = [1, 3, 7, 14, 30, 90],
        FuzzPercent = 10,
        FuzzMinIntervalDays = 7,
        MinDailyGoal = 10,
        MaxDailyGoal = 50,
        AddRateWindowDays = 14,
        ReviewsPerNewCard = 10,
        RoundSize = 5,
        MergeRemainderUpTo = 2,
        PracticeRoundSize = 10,
        ReactivateBox = 2,
    };

    [Fact]
    public void Validate_RuleValues_Succeeds()
    {
        Assert.True(_validator.Validate(name: null, ValidOptions()).Succeeded);
    }

    public static TheoryData<string, Action<SchedulerOptions>> InvalidChanges => new()
    {
        { "no intervals", options => options.IntervalsInDays = [] },
        { "an interval of 0 days", options => options.IntervalsInDays = [1, 0, 7] },
        { "missing fuzz percent", options => options.FuzzPercent = null },
        { "fuzz of 100 %", options => options.FuzzPercent = 100 },
        { "missing round size", options => options.RoundSize = null },
        { "round size 0", options => options.RoundSize = 0 },
        { "negative merge", options => options.MergeRemainderUpTo = -1 },
        { "missing practice round size", options => options.PracticeRoundSize = null },
        { "practice round size 0", options => options.PracticeRoundSize = 0 },
        { "missing reviews per card", options => options.ReviewsPerNewCard = null },
        { "max goal below min goal", options => options.MaxDailyGoal = 5 },
        { "re-activate orbit that doesn't exist", options => options.ReactivateBox = 6 },
        { "missing re-activate orbit", options => options.ReactivateBox = null },
    };

    [Theory]
    [MemberData(nameof(InvalidChanges))]
    public void Validate_InvalidSetting_Fails(string description, Action<SchedulerOptions> makeInvalid)
    {
        var options = ValidOptions();
        makeInvalid(options);

        Assert.True(_validator.Validate(name: null, options).Failed, description);
    }
}
