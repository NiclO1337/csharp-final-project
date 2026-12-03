using System.Runtime.CompilerServices;
using Microsoft.Extensions.Options;
using Orbit.Options;
using Orbit.Services.Scheduling;

namespace Orbit.Services;

/// <summary>
/// Binds the "Scheduler" settings and registers the scheduling classes. The pure classes in
/// Services/Scheduling don't know about options, so the settings are handed to their constructors here.
/// </summary>
public static class SchedulingServiceCollectionExtensions
{
    public static IServiceCollection AddScheduling(this IServiceCollection services, IConfiguration configuration)
    {
        // Checked at startup: a missing or invalid setting stops the app with a clear message
        services.AddOptions<SchedulerOptions>()
            .Bind(configuration.GetSection(SchedulerOptions.SectionName))
            .ValidateDataAnnotations()
            .ValidateOnStart();

        services.AddSingleton(provider =>
        {
            var options = Settings(provider);
            return new IntervalFuzzer(Required(options.FuzzPercent), Required(options.FuzzMinIntervalDays));
        });

        services.AddSingleton(provider =>
        {
            var options = Settings(provider);
            return new LeitnerScheduler(
                options.IntervalsInDays, Required(options.ReactivateBox), provider.GetRequiredService<IntervalFuzzer>());
        });

        services.AddSingleton(provider =>
        {
            var options = Settings(provider);
            return new DailyGoalCalculator(
                Required(options.MinDailyGoal),
                Required(options.MaxDailyGoal),
                Required(options.AddRateWindowDays),
                Required(options.RoundSize),
                Required(options.ReviewsPerNewCard));
        });

        services.AddSingleton(provider =>
        {
            var options = Settings(provider);
            return new ReviewQueue(Required(options.RoundSize), Required(options.MergeRemainderUpTo));
        });

        return services;
    }

    private static SchedulerOptions Settings(IServiceProvider provider) =>
        provider.GetRequiredService<IOptions<SchedulerOptions>>().Value;

    // Never null after startup validation; the throw only guards against skipping it.
    // The compiler fills in "name" with the argument's text, for example "options.RoundSize"
    private static int Required(int? setting, [CallerArgumentExpression(nameof(setting))] string name = "") =>
        setting ?? throw new InvalidOperationException($"{SchedulerOptions.SectionName} setting {name} is missing.");
}
