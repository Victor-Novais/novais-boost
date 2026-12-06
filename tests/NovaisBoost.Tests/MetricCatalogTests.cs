using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class MetricCatalogTests
{
    [Fact]
    public void EmbeddedMetricsMatchThePublishedSchema()
    {
        using var catalog = ReadResource("metrics.json");
        using var schema = ReadResource("metrics.schema.json");

        var result = JsonSchema.Build(schema.RootElement).Evaluate(catalog.RootElement);

        Assert.True(result.IsValid);
        Assert.Equal(162, catalog.RootElement.GetArrayLength());
    }

    [Fact]
    public void SourcesWrittenAsEnglishSentencesHaveAPortugueseText()
    {
        string[] englishWords = ["the", "and", "only", "never", "while", "with", "for", "from", "when", "are", "is", "of"];
        var catalog = MetricCatalog.LoadEmbedded();
        var missing = catalog.Entries
            .Where(metric => metric.Source.Split([' ', ',', ';', '.', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
                .Count(word => englishWords.Contains(word, StringComparer.OrdinalIgnoreCase)) >= 2)
            .Where(metric => metric.SourceText is null || metric.SourceText.Portuguese == metric.SourceText.English)
            .Select(metric => metric.Id).ToArray();
        Assert.Empty(missing);
        Assert.All(catalog.Entries.Where(metric => metric.SourceText is not null), metric =>
        {
            Assert.False(string.IsNullOrWhiteSpace(metric.SourceText!.Portuguese), metric.Id);
            Assert.Equal(metric.Source, metric.SourceText.English);
        });
        var gn03 = catalog.Find("GN-03")!;
        Assert.Contains("nunca como resultado deste PC", gn03.SourceText!.Portuguese, StringComparison.Ordinal);
    }

    [Fact]
    public void CatalogLoadsTheExactIdsAndCountsEveryState()
    {
        var catalog = MetricCatalog.LoadEmbedded();
        Assert.Equal(162, catalog.Coverage.Total);
        Assert.Equal("FPS médio", catalog.Find("FR-01")?.Name.Portuguese);
        Assert.Equal("ms", catalog.Find("NW-01")?.Unit);
        Assert.Null(catalog.Find("FR-14"));
        Assert.Equal(MetricState.Declared, catalog.Find("SH-01")?.State);
        Assert.False(string.IsNullOrWhiteSpace(catalog.Find("SH-01")?.DeclaredReason?.English));
        Assert.Equal("shader-cache", catalog.Find("SH-02")?.Collector);
        Assert.Equal("event-log", catalog.Find("HW-01")?.Collector);
        Assert.Equal("process-activity", catalog.Find("SY-28")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("CP-21")?.State);
        Assert.Equal("etw-kernel", catalog.Find("CP-21")?.Collector);
        Assert.Equal("etw-kernel", catalog.Find("CP-22")?.Collector);
        Assert.Equal("network", catalog.Find("NW-11")?.Collector);
        Assert.Equal("wifi-scan", catalog.Find("NW-12")?.Collector);
        Assert.Equal("wasapi-audio", catalog.Find("AU-01")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("EN-01")?.State);
        Assert.Equal("energy-efficiency", catalog.Find("EN-01")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("ST-01")?.State);
        Assert.Equal("encoder-usage", catalog.Find("ST-01")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("ST-02")?.State);
        Assert.Equal("obs-websocket", catalog.Find("ST-02")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("ST-03")?.State);
        Assert.Equal("obs-capture-cost", catalog.Find("ST-03")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("GN-01")?.State);
        Assert.Equal("benchmark-gain-index", catalog.Find("GN-01")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("GN-02")?.State);
        Assert.Equal("benchmark-gain-index", catalog.Find("GN-02")?.Collector);
        Assert.Equal(MetricState.Native, catalog.Find("GN-03")?.State);
        Assert.Equal("community-gain-evidence", catalog.Find("GN-03")?.Collector);
        Assert.Equal(new MetricCoverage(1, 2, 1), MetricCoverage.Count(
            [MetricState.Bridge, MetricState.Native, MetricState.Bridge, MetricState.Declared]));
    }

    [Theory]
    [InlineData("FR-02", "frames")]
    [InlineData("FR-01", "latency")]
    [InlineData("FR-99", "frames")]
    public void CatalogRejectsDuplicateMisplacedAndOutOfRangeIds(string id, string area)
    {
        using var catalog = ReadResource("metrics.json");
        var metrics = JsonNode.Parse(catalog.RootElement.GetRawText())!.AsArray();
        metrics[0]!["id"] = id;
        metrics[0]!["area"] = area;

        Assert.Throws<InvalidDataException>(() => MetricCatalog.Parse(metrics.ToJsonString()));
    }

    [Theory]
    [InlineData("name")]
    [InlineData("declaredReason")]
    [InlineData("unit")]
    [InlineData("state")]
    public void SchemaRejectsMissingMetadata(string property)
    {
        using var catalog = ReadResource("metrics.json");
        using var schema = ReadResource("metrics.schema.json");
        var metrics = JsonNode.Parse(catalog.RootElement.GetRawText())!.AsArray();
        var metric = metrics.First(entry => entry!["state"]!.GetValue<string>() == "declared")!;
        metric.AsObject().Remove(property);

        Assert.False(JsonSchema.Build(schema.RootElement).Evaluate(JsonSerializer.SerializeToElement(metrics)).IsValid);
    }

    private static JsonDocument ReadResource(string name)
    {
        using var stream = typeof(TweakCatalog).Assembly.GetManifestResourceStream($"Data.{name}")
            ?? throw new InvalidDataException($"Missing metric resource '{name}'.");
        return JsonDocument.Parse(stream);
    }
}
