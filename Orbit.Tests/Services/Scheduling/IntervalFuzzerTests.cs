using Orbit.Services.Scheduling;

namespace Orbit.Tests.Services.Scheduling;

public class IntervalFuzzerTests
{
    // R8 settings: ±10 %, only intervals of 7 days or more
    private readonly IntervalFuzzer _fuzzer = new(fuzzPercent: 10, minIntervalDays: 7);

    [Theory]
    [InlineData(7, 0.9, 6)]     // 6.3
    [InlineData(7, 1.0, 7)]
    [InlineData(7, 1.1, 8)]     // 7.7
    [InlineData(14, 0.9, 13)]   // 12.6
    [InlineData(14, 1.0, 14)]
    [InlineData(14, 1.1, 15)]   // 15.4
    [InlineData(30, 0.9, 27)]
    [InlineData(30, 1.0, 30)]
    [InlineData(30, 1.1, 33)]
    [InlineData(90, 0.9, 81)]
    [InlineData(90, 1.0, 90)]
    [InlineData(90, 1.1, 99)]
    [InlineData(30, 0.93, 28)]  // R8 example: 27.9 → 28
    public void Fuzz_IntervalOfSevenDaysOrMore_MultipliesAndRounds(int intervalDays, double factor, int expectedDays)
    {
        Assert.Equal(expectedDays, _fuzzer.Fuzz(intervalDays, factor));
    }

    [Theory]
    [InlineData(1, 0.9)]
    [InlineData(1, 1.1)]
    [InlineData(3, 0.9)]
    [InlineData(3, 1.1)]
    public void Fuzz_IntervalShorterThanSevenDays_ReturnsIntervalUnchanged(int intervalDays, double factor)
    {
        Assert.Equal(intervalDays, _fuzzer.Fuzz(intervalDays, factor));
    }

    [Fact]
    public void Fuzz_ExactlyHalfADay_RoundsUp()
    {
        // 8 × 1.0625 = 8.5 exactly (both numbers are exact in binary). Banker's rounding would give 8
        Assert.Equal(9, _fuzzer.Fuzz(8, 1.0625));
    }

    [Theory]
    [InlineData(0.89)]
    [InlineData(1.11)]
    public void Fuzz_FactorOutsideFuzzRange_Throws(double factor)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _fuzzer.Fuzz(30, factor));
    }

    [Theory]
    [InlineData(0.0, 0.9)]
    [InlineData(0.25, 0.95)]
    [InlineData(0.5, 1.0)]
    [InlineData(1.0, 1.1)]
    public void FactorFrom_RandomValue_MapsOntoFuzzRange(double randomValue, double expectedFactor)
    {
        Assert.Equal(expectedFactor, _fuzzer.FactorFrom(randomValue), precision: 10);
    }

    [Theory]
    [InlineData(0.0)]
    [InlineData(1.0)]
    public void FactorFrom_EdgeValues_CanBeUsedByFuzz(double randomValue)
    {
        // The smallest and largest factor must not be rejected by Fuzz because of floating-point drift
        var factor = _fuzzer.FactorFrom(randomValue);

        Assert.InRange(_fuzzer.Fuzz(90, factor), 81, 99);
    }

    [Theory]
    [InlineData(-0.1)]
    [InlineData(1.1)]
    public void FactorFrom_ValueOutsideZeroToOne_Throws(double randomValue)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => _fuzzer.FactorFrom(randomValue));
    }

    [Theory]
    [InlineData(-1, 7)]   // negative percent
    [InlineData(100, 7)]  // 100 % could make an interval 0 days
    [InlineData(10, 0)]   // minimum interval below 1 day
    public void Constructor_InvalidSettings_Throws(int fuzzPercent, int minIntervalDays)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new IntervalFuzzer(fuzzPercent, minIntervalDays));
    }
}
