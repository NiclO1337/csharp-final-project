using Orbit.Options;

namespace Orbit.ViewModels;

/// <summary>The numbers the landing page shows, taken from the scheduler settings so the text can never disagree with the rules.</summary>
public sealed record LandingViewModel(IReadOnlyList<OrbitInterval> Orbits, int RoundSize)
{
    public static LandingViewModel FromSettings(SchedulerOptions settings) => new(
        [.. settings.IntervalsInDays.Select(OrbitInterval.FromDays)],
        settings.RoundSize ?? throw new InvalidOperationException($"{SchedulerOptions.SectionName}:{nameof(SchedulerOptions.RoundSize)} is missing."));
}
