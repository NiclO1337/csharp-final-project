using Orbit.Services;

namespace Orbit.Tests.Services;

public class RandomSourceExtensionsTests
{
    // Just below 1 → j = i every time: each item is swapped with itself
    [Fact]
    public void Shuffle_HighestRandomValue_KeepsOrder()
    {
        var shuffled = new FixedRandomSource(0.999).Shuffle(["a", "b", "c", "d"]);

        Assert.Equal(["a", "b", "c", "d"], shuffled);
    }

    // 0 → j = 0 every time: swap 3↔0 (d b c a), 2↔0 (c b d a), 1↔0 (b c d a)
    [Fact]
    public void Shuffle_LowestRandomValue_SwapsEachItemWithFirst()
    {
        var shuffled = new FixedRandomSource(0).Shuffle(["a", "b", "c", "d"]);

        Assert.Equal(["b", "c", "d", "a"], shuffled);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(0.3)]
    [InlineData(0.7)]
    public void Shuffle_AnyRandomValue_KeepsEveryItemOnceAndLeavesInputAlone(double randomValue)
    {
        string[] items = ["a", "b", "c", "d", "e"];

        var shuffled = new FixedRandomSource(randomValue).Shuffle(items);

        Assert.Equal(items.Order(), shuffled.Order());
        Assert.Equal(["a", "b", "c", "d", "e"], items);
    }

    [Fact]
    public void Shuffle_NoItems_ReturnsEmptyList()
    {
        Assert.Empty(new FixedRandomSource(0.5).Shuffle(Array.Empty<int>()));
    }
}
