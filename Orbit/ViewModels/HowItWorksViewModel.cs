using Orbit.Options;
using Orbit.Services.Scheduling;

namespace Orbit.ViewModels;

/// <summary>
/// Every number the "How it works" page mentions, taken from the settings and the goal rules, so the
/// text can never disagree with how the app really behaves (M9).
/// </summary>
public sealed record HowItWorksViewModel(
    IReadOnlyList<OrbitInterval> Orbits,
    int ReactivateBox,
    int RoundSize,
    int PracticeRoundSize,
    int MinDailyGoal,
    int MaxDailyGoal,
    int ReviewsPerNewCard,
    OrbitInterval AddRateWindow,
    TimeOnly DayStart,
    int ExampleBonusNewCards,
    int MonthsToMastery)
{
    /// <summary>The example mission in the bonus-round text ("for example 15 extra if your mission is 30").</summary>
    public const int ExampleMission = 30;

    private const int DaysPerMonth = 30;

    /// <summary>Adding this many cards a day already fills the largest mission.</summary>
    public int CardsPerDayAtMaximum => MaxDailyGoal / ReviewsPerNewCard;

    /// <summary>About how many reviews a day a steady habit of adding cards leads to (never above the largest mission).</summary>
    public int ReviewsPerDayFor(int cardsAddedPerDay) => Math.Min(cardsAddedPerDay * ReviewsPerNewCard, MaxDailyGoal);

    public static HowItWorksViewModel FromSettings(
        SchedulerOptions scheduler, TimeOptions time, DailyGoalCalculator goalCalculator)
    {
        // Correct answers in every orbit, one after another, take the sum of all intervals
        var daysToMastery = scheduler.IntervalsInDays.Sum();

        return new HowItWorksViewModel(
            Orbits: [.. scheduler.IntervalsInDays.Select(OrbitInterval.FromDays)],
            ReactivateBox: Required(scheduler.ReactivateBox, nameof(scheduler.ReactivateBox)),
            RoundSize: Required(scheduler.RoundSize, nameof(scheduler.RoundSize)),
            PracticeRoundSize: Required(scheduler.PracticeRoundSize, nameof(scheduler.PracticeRoundSize)),
            MinDailyGoal: Required(scheduler.MinDailyGoal, nameof(scheduler.MinDailyGoal)),
            MaxDailyGoal: Required(scheduler.MaxDailyGoal, nameof(scheduler.MaxDailyGoal)),
            ReviewsPerNewCard: Required(scheduler.ReviewsPerNewCard, nameof(scheduler.ReviewsPerNewCard)),
            AddRateWindow: OrbitInterval.FromDays(Required(scheduler.AddRateWindowDays, nameof(scheduler.AddRateWindowDays))),
            DayStart: new TimeOnly(Required(time.DayStartHour, nameof(time.DayStartHour)), 0),
            ExampleBonusNewCards: goalCalculator.BonusNewCardLimit(ExampleMission),
            MonthsToMastery: (int)Math.Round((double)daysToMastery / DaysPerMonth, MidpointRounding.AwayFromZero));
    }

    // Never null after startup validation; the throw only guards against skipping it
    private static int Required(int? setting, string name) =>
        setting ?? throw new InvalidOperationException($"Setting {name} is missing.");
}
