using System.Text.Json;
using System.Text.Json.Nodes;
using Json.Schema;
using NovaisBoost.Core;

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
        Assert.Equal(136, catalog.RootElement.GetArrayLength());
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
