using System.Collections.Concurrent;

namespace NovaisBoost.Server.Api.Security;

public interface IRequestRateLimiter
{
    RateLimitDecision TryAcquire(string partitionKey, int limit, TimeSpan window, DateTimeOffset now);
}

public sealed record RateLimitDecision(bool Allowed, TimeSpan RetryAfter);

public sealed class InMemoryRequestRateLimiter : IRequestRateLimiter
{
    private const int MaximumWindowEntries = 100_000;
    private readonly ConcurrentDictionary<string, WindowCounter> _windows = new(StringComparer.Ordinal);
    private long _requestCount;

    public RateLimitDecision TryAcquire(string partitionKey, int limit, TimeSpan window, DateTimeOffset now)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(partitionKey);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(limit);
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(window, TimeSpan.Zero);

        var utcTicks = now.UtcDateTime.Ticks;
        var startTicks = utcTicks - utcTicks % window.Ticks;
        var endTicks = startTicks + window.Ticks;
        var windowKey = $"{window.Ticks}:{startTicks}:{partitionKey}";
        if (!_windows.ContainsKey(windowKey) && _windows.Count >= MaximumWindowEntries)
        {
            windowKey = $"{window.Ticks}:{startTicks}:overflow:{limit}";
        }

        var counter = _windows.GetOrAdd(windowKey, _ => new WindowCounter(endTicks));
        bool allowed;
        lock (counter)
        {
            allowed = counter.Count < limit;
            if (allowed)
            {
                counter.Count++;
            }
        }

        var requestNumber = Interlocked.Increment(ref _requestCount);
        if ((requestNumber & 255) == 0)
        {
            PruneExpiredWindows(utcTicks);
        }

        var retryAfter = allowed
            ? TimeSpan.Zero
            : TimeSpan.FromTicks(Math.Max(TimeSpan.TicksPerSecond, endTicks - utcTicks));
        return new RateLimitDecision(allowed, retryAfter);
    }

    private void PruneExpiredWindows(long utcTicks)
    {
        foreach (var entry in _windows)
        {
            if (entry.Value.EndTicks <= utcTicks)
            {
                _windows.TryRemove(entry.Key, out _);
            }
        }
    }

    private sealed class WindowCounter(long endTicks)
    {
        public long EndTicks { get; } = endTicks;

        public int Count { get; set; }
    }
}
