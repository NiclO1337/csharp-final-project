using System.ComponentModel.DataAnnotations;

namespace Orbit.Options;

/// <summary>
/// The numbers behind the scheduling rules (R1, R8, R9, R12, R15, R16, R7), bound from the "Scheduler"
/// section of appsettings.json and checked at startup. Nullable, so a missing setting fails
/// [Required] instead of silently becoming 0.
/// </summary>
public sealed class SchedulerOptions : IValidatableObject
{
    public const string SectionName = "Scheduler";

    /// <summary>R1: days until the next review for each orbit, for example [1, 3, 7, 14, 30, 90].</summary>
    [MinLength(1)]
    public int[] IntervalsInDays { get; set; } = [];

    /// <summary>R8: how far long intervals may move, in percent, for example 10.</summary>
    [Required]
    [Range(0, 99)]
    public int? FuzzPercent { get; set; }

    /// <summary>R8: intervals shorter than this are never fuzzed, for example 7.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? FuzzMinIntervalDays { get; set; }

    /// <summary>R9: the smallest daily goal, for example 10.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? MinDailyGoal { get; set; }

    /// <summary>R9: the largest daily goal, for example 50.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? MaxDailyGoal { get; set; }

    /// <summary>R9: the add rate is cards added in this many app days ÷ this many days, for example 14.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? AddRateWindowDays { get; set; }

    /// <summary>R9 (§16 #48): about how many reviews per day each new card per day costs, for example 10.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? ReviewsPerNewCard { get; set; }

    /// <summary>R12: cards per round, for example 5.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? RoundSize { get; set; }

    /// <summary>R12: a last round this small joins the round before, for example 2.</summary>
    [Required]
    [Range(0, int.MaxValue)]
    public int? MergeRemainderUpTo { get; set; }

    /// <summary>R16: mastered cards per free-practice round, for example 10.</summary>
    [Required]
    [Range(1, int.MaxValue)]
    public int? PracticeRoundSize { get; set; }

    /// <summary>R7: the orbit a re-activated card goes back to, for example 2.</summary>
    [Required]
    [Range(0, int.MaxValue)]
    public int? ReactivateBox { get; set; }

    /// <summary>Rules that involve more than one setting. Runs after the attributes above have passed.</summary>
    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IntervalsInDays.Any(days => days < 1))
        {
            yield return new ValidationResult("Every interval must be at least 1 day.", [nameof(IntervalsInDays)]);
        }

        if (MinDailyGoal > MaxDailyGoal)
        {
            yield return new ValidationResult(
                $"{nameof(MaxDailyGoal)} must be at least {nameof(MinDailyGoal)}.", [nameof(MaxDailyGoal)]);
        }

        if (ReactivateBox >= IntervalsInDays.Length)
        {
            yield return new ValidationResult(
                $"{nameof(ReactivateBox)} must be one of the orbits in {nameof(IntervalsInDays)}.", [nameof(ReactivateBox)]);
        }
    }
}
