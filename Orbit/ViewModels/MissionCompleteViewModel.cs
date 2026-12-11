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

    /// <summary>The longest a new-star badge may be, all of it: "“…” became a star in your Constellation" (§16 #81).</summary>
    public const int NewStarBadgeMaxLength = 85;

    private const string Placeholder = "{0}";
    private const string Ellipsis = "…";

    /// <summary>
    /// The question as it fits in a new-star badge: whole when the badge stays within <see cref="NewStarBadgeMaxLength"/>,
    /// otherwise cut at the last whole word with "…". The room depends on the language, so the translated badge text
    /// (with its {0}) is passed in.
    /// </summary>
    public static string NewStarQuestion(string question, string badgeTemplate)
    {
        var room = NewStarBadgeMaxLength - (badgeTemplate.Length - Placeholder.Length);
        if (room <= Ellipsis.Length)
        {
            throw new ArgumentException("The badge text leaves no room for the question.", nameof(badgeTemplate));
        }

        return question.Length <= room ? question : Shorten(question, room);
    }

    public static MissionCompleteViewModel From(DaySummary summary, SchedulerOptions scheduler, TimeOptions time) =>
        new(
            summary,
            Required(scheduler.RoundSize, nameof(scheduler.RoundSize)),
            Required(scheduler.PracticeRoundSize, nameof(scheduler.PracticeRoundSize)),
            new TimeOnly(Required(time.DayStartHour, nameof(time.DayStartHour)), 0));

    // Cut to fit maxLength with the ellipsis: at the last space when the cut falls inside a word (unless that would lose
    // more than half), never between the two halves of an emoji, and without a comma or similar left before the "…"
    private static string Shorten(string text, int maxLength)
    {
        var length = maxLength - Ellipsis.Length;
        if (!char.IsWhiteSpace(text[length]))
        {
            var lastSpace = text.LastIndexOf(' ', length - 1);
            if (lastSpace > length / 2)
            {
                length = lastSpace;
            }
        }

        if (char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length].TrimEnd(' ', ',', ';', ':', '-') + Ellipsis;
    }

    // Never null after startup validation; the throw only guards against skipping it
    private static int Required(int? setting, string name) =>
        setting ?? throw new InvalidOperationException($"Setting {name} is missing.");
}
