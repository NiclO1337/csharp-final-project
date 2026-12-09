using Orbit.Options;

namespace Orbit.ViewModels;

/// <summary>
/// The study page (M6). The cards come later from the study API; the page only carries what study.js needs to show
/// them in words: the mode and each orbit's interval (for "See you in 1 month"). The orbit names come from .resx.
/// </summary>
/// <param name="Mode">One of <see cref="StudyModes"/>.</param>
public sealed record StudyPageViewModel(string Mode, IReadOnlyList<OrbitInterval> Orbits)
{
    public static StudyPageViewModel From(string mode, SchedulerOptions scheduler) =>
        new(mode, [.. scheduler.IntervalsInDays.Select(OrbitInterval.FromDays)]);
}
