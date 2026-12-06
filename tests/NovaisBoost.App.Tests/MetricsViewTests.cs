using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class MetricsViewTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public MetricsViewTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    [Fact]
    public void JsonListsEveryMetricWithStateSourceAndCoverage()
    {
        var catalog = MetricCatalog.LoadEmbedded();
        using var json = CommandLineTests.Serialize(MetricsView.Report(catalog));
        var root = json.RootElement;
        var coverage = root.GetProperty("coverage");
        Assert.Equal(161, coverage.GetProperty("total").GetInt32());
        Assert.Equal(catalog.Coverage.Native, coverage.GetProperty("native").GetInt32());
        Assert.Equal(MetricsView.Percent(catalog.Coverage), coverage.GetProperty("percent").GetDouble());
        Assert.Equal(161, root.GetProperty("metrics").GetArrayLength());
        Assert.Equal(12, root.GetProperty("areas").GetArrayLength());
        var metrics = root.GetProperty("metrics").EnumerateArray().ToArray();
        var fps = metrics.Single(metric => metric.GetProperty("id").GetString() == "FR-01");
        Assert.Equal("native", fps.GetProperty("state").GetString());
        Assert.Equal("presentmon", fps.GetProperty("collector").GetString());
        Assert.All(metrics.Where(metric => metric.GetProperty("state").GetString() == "declared"),
            metric => Assert.False(string.IsNullOrWhiteSpace(metric.GetProperty("reason").GetString())));
    }

    [Fact]
    public void PercentCountsNativeAndBridgeOverTotal()
    {
        Assert.Equal(50, MetricsView.Percent(new MetricCoverage(1, 1, 2)));
        Assert.Equal(0, MetricsView.Percent(new MetricCoverage(0, 0, 0)));
        Assert.Equal(43.4, MetricsView.Percent(new MetricCoverage(59, 0, 77)));
        Assert.Equal(31.3, MetricsView.Percent(new MetricCoverage(5, 0, 11)));
    }

    [Fact]
    public void ScreenShowsAreasLegendAndEveryId()
    {
        var terminal = new TestConsole().Width(200);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            MetricsView.Draw(MetricCatalog.LoadEmbedded());
            Assert.Contains(Strings.T("metrics.title"), terminal.Output);
            Assert.Contains(Strings.T("metrics.area.network"), terminal.Output);
            Assert.Contains("NW-10", terminal.Output);
            Assert.Contains("DS-01", terminal.Output);
            Assert.Contains("FR-01", terminal.Output);
            Assert.Contains("presentmon", terminal.Output);
        }
        finally { AnsiConsole.Console = previous; }
    }
}
