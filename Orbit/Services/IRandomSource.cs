namespace Orbit.Services;

/// <summary>The one place the app gets random numbers from, so tests can replace it with a fixed value.</summary>
public interface IRandomSource
{
    /// <summary>A random number from 0 (inclusive) to 1 (exclusive).</summary>
    double NextDouble();
}
