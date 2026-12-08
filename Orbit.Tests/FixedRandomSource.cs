using Orbit.Services;

namespace Orbit.Tests;

/// <summary>A random source that always returns the same value, so fuzz (R8) is predictable in tests.</summary>
public sealed class FixedRandomSource(double value) : IRandomSource
{
    public double NextDouble() => value;
}
