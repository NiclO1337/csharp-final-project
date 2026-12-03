using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Orbit.Services;
using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services;

public class SchedulingServiceCollectionExtensionsTests
{
    private static readonly DateOnly _today = new(2026, 12, 4);

    // The app's real appsettings.json (copied next to the test assembly by the build)
    private static ServiceProvider BuildWithAppSettings() =>
        Build(new ConfigurationBuilder().AddJsonFile("appsettings.json").Build());

    private static ServiceProvider Build(IConfiguration configuration) =>
        new ServiceCollection().AddScheduling(configuration).BuildServiceProvider();

    [Fact]
    public void AddScheduling_AppSettings_SchedulerFollowsR1Intervals()
    {
        using var provider = BuildWithAppSettings();
        var scheduler = provider.GetRequiredService<LeitnerScheduler>();
        var card = new CardSchedule(0, false, _today, false);
        int[] expectedIntervals = [3, 7, 14, 30, 90];

        foreach (var expectedDays in expectedIntervals)
        {
            card = scheduler.ApplyAnswer(card, isCorrect: true, _today, fuzzFactor: 1.0);

            Assert.Equal(_today.AddDays(expectedDays), card.NextReviewDate);
        }
    }

    [Fact]
    public void AddScheduling_AppSettings_ReactivatesToOrbit2()
    {
        using var provider = BuildWithAppSettings();
        var scheduler = provider.GetRequiredService<LeitnerScheduler>();

        var result = scheduler.Reactivate(new CardSchedule(5, false, null, true), _today);

        Assert.Equal(2, result.Box);
    }

    [Fact]
    public void AddScheduling_AppSettings_FuzzIsTenPercentFromSevenDays()
    {
        using var provider = BuildWithAppSettings();
        var fuzzer = provider.GetRequiredService<IntervalFuzzer>();

        Assert.Equal(0.9, fuzzer.FactorFrom(0.0), precision: 10);
        Assert.Equal(1.1, fuzzer.FactorFrom(1.0), precision: 10);
        Assert.Equal(3, fuzzer.Fuzz(3, 1.1));
        Assert.Equal(8, fuzzer.Fuzz(7, 1.1));
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(24, 15)]
    [InlineData(140, 50)]
    public void AddScheduling_AppSettings_GoalFollowsR9(int cardsAdded, int expectedGoal)
    {
        using var provider = BuildWithAppSettings();

        Assert.Equal(expectedGoal, provider.GetRequiredService<DailyGoalCalculator>().CalculateGoal(cardsAdded));
    }

    [Theory]
    [InlineData(7, 7)]
    [InlineData(8, 5)]
    public void AddScheduling_AppSettings_RoundsFollowR12(int remaining, int expectedRound)
    {
        using var provider = BuildWithAppSettings();

        Assert.Equal(expectedRound, provider.GetRequiredService<ReviewQueue>().NextRoundSize(remaining));
    }

    [Fact]
    public void AddScheduling_MissingSetting_ThrowsValidationErrorNamingIt()
    {
        var withoutRoundSize = new ConfigurationBuilder()
            .AddJsonFile("appsettings.json")
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Scheduler:RoundSize"] = "" })
            .Build();
        using var provider = Build(withoutRoundSize);

        var error = Assert.Throws<OptionsValidationException>(() => provider.GetRequiredService<ReviewQueue>());
        Assert.Contains("RoundSize", error.Message);
    }
}
