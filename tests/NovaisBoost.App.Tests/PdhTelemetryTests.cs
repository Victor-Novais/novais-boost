using NovaisBoost.App.Telemetry;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class PdhTelemetryTests
{
    [Fact]
    public void PdhSourcePublishesExactlyTheCatalogCollectorIds() =>
        Assert.Equal(MetricCollectors.Published["pdh"].Order(StringComparer.Ordinal), PerfCounterSource.Description.MetricIds.Order(StringComparer.Ordinal));

    [Fact]
    public void SourcePrimesTheQueryKeepsUncappedValuesAndReportsMissingCounters()
    {
        var api = new PdhFixture();
        var source = new PerfCounterSource(api);
        Assert.True(source.Start());
        Assert.Equal(1, api.Collects);
        Assert.Empty(api.Reads);

        var samples = source.Sample(DateTimeOffset.UnixEpoch).ToDictionary(sample => sample.MetricId, StringComparer.Ordinal);
        Assert.Equal(2, api.Collects);
        Assert.Equal(125.5, samples["CP-01"].Value);
        Assert.Contains("% Processor Utility", samples["CP-01"].Source);
        Assert.Equal(MetricQuality.Unavailable, samples["RM-17"].Quality);
        Assert.Null(samples["RM-17"].Value);
        Assert.Equal(MetricQuality.Unavailable, samples["CP-15"].Quality);

        source.Stop();
        source.Stop();
        Assert.Equal(1, api.Closes);
    }

    [Fact]
    public void FailureToPrimeReleasesTheHandleAndLeavesTheSourceUnavailable()
    {
        var api = new PdhFixture { CanCollect = false };
        var source = new PerfCounterSource(api);
        Assert.False(source.Start());
        Assert.All(source.Sample(DateTimeOffset.UnixEpoch), metric => Assert.Equal(MetricQuality.Unavailable, metric.Quality));
        source.Stop();
        Assert.Equal(1, api.Closes);
    }

    [WindowsFact]
    public void NativeQueryCanReadNonNegativeCountersWhenTheyAreExposed()
    {
        var source = new PerfCounterSource();
        try
        {
            var available = source.Start();
            var values = source.Sample(DateTimeOffset.UnixEpoch).ToArray();
            Assert.Equal(source.Descriptor.MetricIds, values.Select(value => value.MetricId));
            if (!available)
                Assert.All(values, value => Assert.Null(value.Value));
            Assert.All(values.Where(value => value.Value.HasValue), value => Assert.True(double.IsFinite(value.Value!.Value) && value.Value >= 0));
        }
        finally
        {
            source.Stop();
        }
    }

    private sealed class PdhFixture : IPdhApi
    {
        private readonly Dictionary<nint, string> _paths = [];
        public List<string> Reads { get; } = [];
        public bool CanCollect { get; init; } = true;
        public int Collects { get; private set; }
        public int Closes { get; private set; }

        public bool Open(out nint query)
        {
            query = 1;
            return true;
        }

        public bool Add(nint query, string path, out nint counter)
        {
            Assert.Equal(1, query);
            counter = _paths.Count + 1;
            if (path.EndsWith("Page Faults/sec", StringComparison.Ordinal))
                return false;
            _paths.Add(counter, path);
            return true;
        }

        public bool Collect(nint query)
        {
            Collects++;
            return CanCollect;
        }

        public double? Read(nint counter)
        {
            Reads.Add(_paths[counter]);
            return _paths[counter].Contains("Context Switches", StringComparison.Ordinal) ? double.NaN : 125.5;
        }

        public void Close(nint query) => Closes++;
    }
}
