using NovaisBoost.App.Telemetry;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class TelemetryHostTests
{
    [Fact]
    public void IndependentSourcesShareTheMonotonicTickAndReleaseResources()
    {
        using var log = new MenuFixture();
        var clock = new ManualClock();
        var one = new Source("one", "FR-01") { DuringSample = () => clock.Advance(10) };
        var two = new Source("two", "FR-02");
        using var host = new TelemetryHost(MetricCatalog.LoadEmbedded(), [one, two], Budget(100, 10), log, clock);
        host.Start();
        host.Start();
        clock.Advance(300);
        clock.WallTime = clock.WallTime.AddHours(-1);
        host.Sample();

        Assert.Equal(1, one.Started);
        Assert.Equal(1, two.Started);
        Assert.Equal(2, host.Session.Report().Count);
        Assert.All(host.Session.Report(), series => Assert.Equal(DateTimeOffset.UnixEpoch.AddMilliseconds(300), series.Latest?.Timestamp));

        host.Dispose();
        host.Dispose();
        Assert.Equal(1, one.Stopped);
        Assert.Equal(1, two.Stopped);
        Assert.Equal(TelemetrySourceState.Stopped, host.States["one"]);
        Assert.Throws<ObjectDisposedException>(host.Sample);
    }

    [Fact]
    public void HostRejectsExcessiveEstimatesAndClosesASourceThatExceedsItsMeasuredBudget()
    {
        using var log = new MenuFixture();
        var clock = new ManualClock();
        var expensive = new Source("expensive", "FR-01", Budget(10, 3));
        var slow = new Source("slow", "FR-02", Budget(10, 1)) { DuringSample = () => clock.Advance(101) };
        var last = new Source("last", "FR-03", Budget(10, 1));
        using var host = new TelemetryHost(MetricCatalog.LoadEmbedded(), [expensive, slow, last], Budget(100, 2), log, clock);
        host.Start();
        Assert.Equal(TelemetrySourceState.OverBudget, host.States["expensive"]);
        Assert.Equal(0, expensive.Started);
        for (var tick = 1; tick < TelemetryHost.MaxConsecutiveOverruns; tick++)
        {
            host.Sample();
            Assert.Equal(TelemetrySourceState.Active, host.States["slow"]);
        }
        host.Sample();
        Assert.Equal(TelemetrySourceState.OverBudget, host.States["slow"]);
        Assert.Equal(1, slow.Stopped);
        Assert.Equal(0, last.Sampled);

        host.Sample();
        Assert.Equal(1, last.Sampled);
        Assert.Contains(log.Messages, entry => entry.Contains("measured sampling budget", StringComparison.Ordinal));
    }

    [Fact]
    public void OneSlowSampleDoesNotCloseASource()
    {
        using var log = new MenuFixture();
        var clock = new ManualClock();
        var slowOnce = 0;
        var source = new Source("pdh-like", "CP-01", Budget(10, 1)) { DuringSample = () => clock.Advance(++slowOnce % 2 == 1 ? 150 : 5) };
        using var host = new TelemetryHost(MetricCatalog.LoadEmbedded(), [source], Budget(100, 2), log, clock);
        host.Start();
        for (var tick = 0; tick < 20; tick++)
            host.Sample();
        Assert.Equal(TelemetrySourceState.Active, host.States["pdh-like"]);
        Assert.Equal(20, source.Sampled);
        Assert.DoesNotContain(log.Messages, entry => entry.Contains("measured sampling budget", StringComparison.Ordinal));
    }

    [Fact]
    public void MissingAndFaultySourcesLeaveTheOtherSourcesOperational()
    {
        using var log = new MenuFixture();
        var absent = new Source("absent", "FR-01") { Available = false };
        var faulty = new Source("faulty", "FR-02") { DuringSample = () => throw new IOException("broken fixture") };
        var unknown = new Source("unknown", "FR-03") { ReturnedMetric = "CP-01" };
        var healthy = new Source("healthy", "FR-04");
        using var host = new TelemetryHost(MetricCatalog.LoadEmbedded(), [absent, faulty, unknown, healthy], Budget(100, 10), log,
            new ManualClock());
        Assert.Throws<InvalidOperationException>(host.Sample);
        host.Start();
        host.Sample();

        Assert.Equal(TelemetrySourceState.Unavailable, host.States["absent"]);
        Assert.Equal(TelemetrySourceState.Failed, host.States["faulty"]);
        Assert.Equal(TelemetrySourceState.Failed, host.States["unknown"]);
        Assert.Equal(TelemetrySourceState.Active, host.States["healthy"]);
        Assert.Equal(1, absent.Stopped);
        Assert.Equal(1, faulty.Stopped);
        Assert.Equal("FR-04", Assert.Single(host.Session.Report()).MetricId);
        Assert.Contains(log.Messages, entry => entry.Contains("broken fixture", StringComparison.Ordinal));
    }

    [Fact]
    public void UndeclaredMetricsAreRejectedBeforeOpeningASource()
    {
        using var log = new MenuFixture();
        var source = new Source("unknown", "FR-99");
        Assert.Throws<ArgumentException>(() => new TelemetryHost(MetricCatalog.LoadEmbedded(), [source], Budget(100, 10), log));
        Assert.Equal(0, source.Started);
    }

    private static TelemetryCost Budget(int wall, int cpu) => new(TimeSpan.FromMilliseconds(wall), TimeSpan.FromMilliseconds(cpu));

    private sealed class ManualClock : TimeProvider
    {
        private long _ticks;
        public DateTimeOffset WallTime { get; set; } = DateTimeOffset.UnixEpoch;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override DateTimeOffset GetUtcNow() => WallTime;
        public void Advance(int milliseconds) => _ticks += TimeSpan.FromMilliseconds(milliseconds).Ticks;
    }

    private sealed class Source(string id, string metric, TelemetryCost cost = default) : ITelemetrySource
    {
        public TelemetrySourceDescriptor Descriptor { get; } = new(id, [metric], cost);
        public int Started { get; private set; }
        public int Sampled { get; private set; }
        public int Stopped { get; private set; }
        public bool Available { get; init; } = true;
        public Action? DuringSample { get; init; }
        public string? ReturnedMetric { get; init; }

        public bool Start()
        {
            Started++;
            return Available;
        }

        public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
        {
            Sampled++;
            DuringSample?.Invoke();
            return [new(ReturnedMetric ?? metric, timestamp.AddMinutes(-1), 10, id)];
        }

        public void Stop() => Stopped++;
    }
}
