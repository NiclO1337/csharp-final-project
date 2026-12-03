namespace Orbit.Services;

public sealed class RandomSource : IRandomSource
{
    // Random.Shared is thread-safe, so one instance can serve every request
    public double NextDouble() => Random.Shared.NextDouble();
}
