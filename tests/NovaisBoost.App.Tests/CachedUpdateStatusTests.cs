using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class CachedUpdateStatusTests
{
    [Theory]
    [InlineData(0, false)]
    [InlineData(2, true)]
    [InlineData(null, null)]
    [InlineData(-1, null)]
    public void PendingUpdatesAreReadFromCacheWithoutUpgradingTheService(int? count, bool? expected)
    {
        var settings = (Online: true, Upgrade: true);
        var reader = new CachedUpdateStatus((online, upgrade) => { settings = (online, upgrade); return count; }, TimeSpan.FromSeconds(2));

        Assert.Equal(expected, reader.Read());
        Assert.Equal((false, false), settings);
    }

    [Fact]
    public async Task TimedOutReadsReuseTheInFlightSearch()
    {
        var release = new TaskCompletionSource<int?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var started = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var calls = 0;
        var reader = new CachedUpdateStatus((_, _) =>
        {
            Interlocked.Increment(ref calls);
            started.TrySetResult();
            return release.Task.GetAwaiter().GetResult();
        }, TimeSpan.FromMilliseconds(50));

        try
        {
            Assert.Null(reader.Read());
            await started.Task.WaitAsync(TimeSpan.FromSeconds(2));
            Assert.Null(reader.Read());
            Assert.Equal(1, Volatile.Read(ref calls));
        }
        finally
        {
            release.TrySetResult(0);
        }
    }
}
