using Orbit.Options;
using Orbit.Services;

namespace Orbit.ViewModels;

/// <summary>
/// The "Mission complete" page (M6, wireframe mission-complete.png): today's summary and the numbers from the settings
/// that the choices mention, so the text never disagrees with how the app behaves.
/// </summary>
/// <param name="BonusRoundSize">"5 more cards" (R12 round size).</param>
/// <param name="PracticeRoundSize">"10 random mastered cards" (R16).</param>
/// <param name="NextMissionAt">"Your next mission is ready tomorrow from 04:00" (the app day's start).</param>
public sealed record MissionCompleteViewModel(
    DaySummary Summary, int BonusRoundSize, int PracticeRoundSize, TimeOnly NextMissionAt)
{
    /// <summary>"15 Learn-atunities today.", "1 Learn-atunity today." or, with no answers, "Nothing was due today."</summary>
    public string AnsweredResourceKey => Summary.Answered switch
    {
        0 => "MissionNothingDue",
        1 => "MissionAnsweredOne",
        _ => "MissionAnsweredMany",
    };

    /// <summary>"9 moved out to a wider orbit." Null when none did: the summary only says positive things (R18).</summary>
    public string? MovedOutResourceKey => Summary.MovedOut switch
    {
        0 => null,
        1 => "MissionMovedOutOne",
        _ => "MissionMovedOutMany",
    };

    public static MissionCompleteViewModel From(DaySummary summary, SchedulerOptions scheduler, TimeOptions time) =>
        new(
            summary,
            Required(scheduler.RoundSize, nameof(scheduler.RoundSize)),
            Required(scheduler.PracticeRoundSize, nameof(scheduler.PracticeRoundSize)),
            new TimeOnly(Required(time.DayStartHour, nameof(time.DayStartHour)), 0));

    // Never null after startup validation; the throw only guards against skipping it
    private static int Required(int? setting, string name) =>
        setting ?? throw new InvalidOperationException($"Setting {name} is missing.");
}
