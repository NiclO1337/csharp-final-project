namespace Orbit.Services.Scheduling;

/// <summary>
/// R8: spreads out long intervals by a random ±percent, so cards added on the same day
/// don't all come back on the same day. Pure: the random value or factor is passed in.
/// </summary>
public sealed class IntervalFuzzer
{
    private readonly double _fuzzFraction;
    private readonly int _minIntervalDays;

    /// <param name="fuzzPercent">How far the interval may move, for example 10 → factor 0.9–1.1.</param>
    /// <param name="minIntervalDays">Shorter intervals are never fuzzed, for example 7 (so 1 and 3 days stay exact).</param>
    public IntervalFuzzer(int fuzzPercent, int minIntervalDays)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(fuzzPercent);
        ArgumentOutOfRangeException.ThrowIfGreaterThanOrEqual(fuzzPercent, 100);
        ArgumentOutOfRangeException.ThrowIfLessThan(minIntervalDays, 1);

        _fuzzFraction = fuzzPercent / 100.0;
        _minIntervalDays = minIntervalDays;
    }

    private double MinFactor => 1 - _fuzzFraction;

    private double MaxFactor => 1 + _fuzzFraction;

    /// <summary>Turns a random value in [0, 1] into a fuzz factor, for example 0 → 0.9, 0.5 → 1.0, 1 → 1.1.</summary>
    public double FactorFrom(double randomValue)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(randomValue);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(randomValue, 1);

        // Written as 1 ± fraction so 0, 0.5 and 1 give exactly MinFactor, 1.0 and MaxFactor (no floating-point drift)
        return 1 + (((2 * randomValue) - 1) * _fuzzFraction);
    }

    /// <summary>Multiplies the interval by the factor and rounds to whole days (a half day rounds up).</summary>
    public int Fuzz(int intervalDays, double factor)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(intervalDays, 1);
        ArgumentOutOfRangeException.ThrowIfLessThan(factor, MinFactor);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(factor, MaxFactor);

        if (intervalDays < _minIntervalDays)
        {
            return intervalDays;
        }

        return (int)Math.Round(intervalDays * factor, MidpointRounding.AwayFromZero);
    }
}
