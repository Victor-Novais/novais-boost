using System.Globalization;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class TelemetrySessionTests
{
    private static readonly DateTimeOffset Start = DateTimeOffset.UnixEpoch;

    [Fact]
    public void RingRetainsNewestSamplesAndInterpolatesPercentiles()
    {
        var series = new MetricSeries(4);
        Assert.Empty(series.Snapshot());
        Assert.Null(series.Summarize());
        foreach (var number in new[] { 99, 2, 4, 8, 10 })
            series.Add(Reading(number));

        Assert.Equal([2d, 4, 8, 10], series.Snapshot().Select(sample => sample.Value!.Value));
        var stats = Assert.IsType<MetricStatistics>(series.Summarize());
        Assert.Equal(4, stats.Count);
        Assert.Equal(6, stats.Mean);
        Assert.Equal(2, stats.Minimum);
        Assert.Equal(10, stats.Maximum);
        Assert.Equal(6, stats.P50);
        Assert.Equal(9.7, stats.P95, 3);
        Assert.Equal(9.94, stats.P99, 3);
        Assert.Equal(9.994, stats.P999, 3);
        Assert.Equal(Math.Sqrt(10), stats.StandardDeviation);
    }

    [Fact]
    public void SessionEnforcesTheWindowAndCapacityWithoutMixingDimensions()
    {
        var session = new TelemetrySession(MetricCatalog.LoadEmbedded(), Start, capacity: 1, seriesLimit: 2);
        Assert.False(session.Record(Reading(1) with { Timestamp = Start.AddSeconds(-1) }));
        Assert.False(session.Record(Reading(1) with { MetricId = "fake" }));
        Assert.False(session.Record(Reading(double.NaN)));
        Assert.False(session.Record(Reading(1) with { Source = " " }));
        Assert.False(session.Record(Reading(1) with { Text = "both" }));
        Assert.False(session.Record(Reading(1) with { Quality = MetricQuality.Unavailable }));

        Assert.True(session.Record(Reading(1) with { Dimension = "one" }));
        Assert.True(session.Record(Reading(2) with { Dimension = "two" }));
        Assert.False(session.Record(Reading(3) with { Dimension = "three" }));
        Assert.True(session.Record(Reading(4) with { Dimension = "one" }));
        session.Stop(Start.AddSeconds(1));
        Assert.False(session.Record(Reading(3) with { Dimension = "one" }));

        var report = session.Report();
        Assert.Equal(["one", "two"], report.Select(item => item.Dimension));
        Assert.Equal([4d, 2], report.Select(item => item.Statistics!.Mean));
        Assert.All(session.Report(includeStatistics: false), item => Assert.Null(item.Statistics));
    }

    [Fact]
    public void TextAndUnavailableReadingsAreExportedWithoutInventingNumericSamples()
    {
        var session = new TelemetrySession(MetricCatalog.LoadEmbedded(), Start);
        Assert.True(session.Record(new("SY-13", Start, null, "fixture", Text: "=name, \"test\"")));
        Assert.True(session.Record(new("FR-01", Start.AddSeconds(1), null, "fixture", MetricQuality.Unavailable)));
        Assert.True(session.Record(Reading(10.25)));
        Assert.Single(session.Report(), item => item.Statistics?.Count == 1);
        var current = session.Report().Single(item => item.MetricId == "FR-01");
        Assert.Equal(MetricQuality.Unavailable, current.Latest?.Quality);

        using var output = new StringWriter(CultureInfo.GetCultureInfo("pt-BR"));
        session.WriteCsv(output);
        var csv = output.ToString();
        Assert.Contains("metricId,timestamp,value,text,source,quality,dimension", csv);
        Assert.Contains("\"'=name, \"\"test\"\"\"", csv);
        Assert.Contains(",10.25,,\"frame fixture\",Measured,", csv);
        Assert.Contains(",,,\"fixture\",Unavailable,", csv);
    }

    private static MetricSample Reading(double value) => new("FR-01", Start, value, "frame fixture");
}
