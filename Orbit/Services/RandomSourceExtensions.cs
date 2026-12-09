namespace Orbit.Services;

public static class RandomSourceExtensions
{
    /// <summary>
    /// The items in a random order (Fisher–Yates: every order is equally likely). Returns a new list; the input
    /// is not changed. Uses <paramref name="random"/>, so tests decide the order.
    /// </summary>
    public static List<T> Shuffle<T>(this IRandomSource random, IEnumerable<T> items)
    {
        List<T> shuffled = [.. items];

        // From the end: swap each item with a random one at or before it
        for (var i = shuffled.Count - 1; i > 0; i--)
        {
            // NextDouble is below 1, so j is at most i
            var j = (int)(random.NextDouble() * (i + 1));
            (shuffled[i], shuffled[j]) = (shuffled[j], shuffled[i]);
        }

        return shuffled;
    }
}
