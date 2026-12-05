using Orbit.ViewModels;

namespace Orbit.Tests.ViewModels;

public class OrbitIntervalTests
{
    [Theory]
    // The R1 intervals, as the info page names them
    [InlineData(1, 1, IntervalUnit.Day)]
    [InlineData(3, 3, IntervalUnit.Day)]
    [InlineData(7, 1, IntervalUnit.Week)]
    [InlineData(14, 2, IntervalUnit.Week)]
    [InlineData(30, 1, IntervalUnit.Month)]
    [InlineData(90, 3, IntervalUnit.Month)]
    // Other settings still read naturally
    [InlineData(10, 10, IntervalUnit.Day)]
    [InlineData(21, 3, IntervalUnit.Week)]
    [InlineData(60, 2, IntervalUnit.Month)]
    [InlineData(210, 7, IntervalUnit.Month)]   // divisible by both 7 and 30: months win
    // Cookie lifetimes on the privacy page
    [InlineData(365, 1, IntervalUnit.Year)]
    [InlineData(730, 2, IntervalUnit.Year)]
    public void FromDays_Days_ReturnsLargestWholeUnit(int days, int expectedCount, IntervalUnit expectedUnit)
    {
        Assert.Equal(new OrbitInterval(expectedCount, expectedUnit), OrbitInterval.FromDays(days));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-7)]
    public void FromDays_LessThanOneDay_Throws(int days)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OrbitInterval.FromDays(days));
    }

    [Theory]
    [InlineData(1, IntervalUnit.Day, "IntervalDay")]
    [InlineData(3, IntervalUnit.Day, "IntervalDays")]
    [InlineData(1, IntervalUnit.Week, "IntervalWeek")]
    [InlineData(2, IntervalUnit.Week, "IntervalWeeks")]
    [InlineData(1, IntervalUnit.Month, "IntervalMonth")]
    [InlineData(3, IntervalUnit.Month, "IntervalMonths")]
    [InlineData(1, IntervalUnit.Year, "IntervalYear")]
    [InlineData(2, IntervalUnit.Year, "IntervalYears")]
    public void ResourceKey_CountAndUnit_IsSingularOnlyForOne(int count, IntervalUnit unit, string expected)
    {
        Assert.Equal(expected, new OrbitInterval(count, unit).ResourceKey);
    }
}
