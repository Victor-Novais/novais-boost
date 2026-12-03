using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class FormFactorAndMemoryStatsTests
{
    [Fact]
    public void MemoryListsConvertAllPrioritiesAndHandleZeroPages()
    {
        Assert.Equal(new MemoryStats(20_480, 147_456), MemoryStats.From(2, 3, [1, 2, 3, 4, 5, 6, 7, 8], 4096));
        Assert.Equal(default, MemoryStats.From(0, 0, new ulong[8], 4096));
    }

    [Fact]
    public void MemoryListsRejectOverflowBetweenPageCountsAndWithinByteConversions()
    {
        Assert.Throws<OverflowException>(() => MemoryStats.From(ulong.MaxValue, 1, [], 4096));
        Assert.Throws<OverflowException>(() => MemoryStats.From(0, 0, [ulong.MaxValue, 1], 4096));
        Assert.Throws<OverflowException>(() => MemoryStats.From(ulong.MaxValue / 4096, 0, [], 4096));
        Assert.Throws<ArgumentOutOfRangeException>(() => MemoryStats.From(0, 0, [], 0));
    }
}
