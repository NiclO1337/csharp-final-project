namespace Orbit.ViewModels;

/// <summary>
/// An orbit's interval (or another whole number of days, like a cookie lifetime) in words people use: 7 days is
/// "1 week", 90 days is "3 months" (a month counts as 30 days, like in the rules), 365 days is "1 year". The view turns it into text with the resource named by <see cref="ResourceKey"/>.
/// </summary>
public sealed record OrbitInterval(int Count, IntervalUnit Unit)
{
    private const int DaysPerWeek = 7;
    private const int DaysPerMonth = 30;
    private const int DaysPerYear = 365;

    public static OrbitInterval FromDays(int days)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(days, 1);

        if (days % DaysPerYear == 0)
        {
            return new OrbitInterval(days / DaysPerYear, IntervalUnit.Year);
        }

        if (days % DaysPerMonth == 0)
        {
            return new OrbitInterval(days / DaysPerMonth, IntervalUnit.Month);
        }

        if (days % DaysPerWeek == 0)
        {
            return new OrbitInterval(days / DaysPerWeek, IntervalUnit.Week);
        }

        return new OrbitInterval(days, IntervalUnit.Day);
    }

    /// <summary>For example "IntervalDay" for 1 day and "IntervalWeeks" for 2 weeks; the text has a {0} for the count.</summary>
    public string ResourceKey => $"Interval{Unit}{(Count == 1 ? string.Empty : "s")}";
}
