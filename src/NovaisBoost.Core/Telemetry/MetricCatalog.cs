using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Json.Schema;

namespace NovaisBoost.Core.Telemetry;

public enum MetricState { Native, Bridge, Declared }

public sealed record LocalizedMetricText(
    [property: JsonPropertyName("pt-BR")] string Portuguese,
    [property: JsonPropertyName("en-US")] string English);

public sealed record MetricDefinition(string Id, string Area, LocalizedMetricText Name, string Unit,
    bool? HigherIsBetter, MetricState State, IReadOnlyList<MetricState> TargetStates, string Source, string Phase,
    LocalizedMetricText? DeclaredReason = null, string? Collector = null, LocalizedMetricText? SourceText = null)
{
    /// <summary>The source as shown to the user: the translated description when the catalog has one, otherwise the technical source.</summary>
    public string DisplaySource => SourceText is { } text ? Strings.T(text) : Source;
}

public sealed record MetricCoverage(int Native, int Bridge, int Declared)
{
    public int Total => Native + Bridge + Declared;

    public static MetricCoverage Count(IEnumerable<MetricState> states)
    {
        var counts = states.CountBy(state => state).ToDictionary();
        return new(counts.GetValueOrDefault(MetricState.Native), counts.GetValueOrDefault(MetricState.Bridge),
            counts.GetValueOrDefault(MetricState.Declared));
    }
}

public sealed class MetricCatalog
{
    private static readonly (string Prefix, string Area, int Count)[] Groups =
    [
        ("FR", "frames", 13), ("LT", "latency", 12), ("CP", "cpu", 22), ("GP", "gpu", 20),
        ("RM", "memory", 21), ("DK", "storage", 16), ("SY", "system", 28), ("NW", "network", 12),
        ("DS", "display", 5), ("SH", "frames", 2), ("AU", "audio", 1), ("EN", "energy", 1),
        ("ST", "streaming", 3), ("GN", "frames", 3)
    ];

    private static readonly Lazy<JsonSchema> Schema = new(() => JsonSchema.Build(JsonElement.Parse(ReadResource("metrics.schema.json"))));
    private static readonly Lazy<MetricCatalog> Embedded = new(() => Parse(ReadResource("metrics.json")));
    private readonly IReadOnlyDictionary<string, MetricDefinition> _metrics;

    private MetricCatalog(MetricDefinition[] entries)
    {
        Entries = Array.AsReadOnly(entries);
        _metrics = entries.ToDictionary(entry => entry.Id, StringComparer.Ordinal);
        Coverage = MetricCoverage.Count(entries.Select(entry => entry.State));
    }

    public IReadOnlyList<MetricDefinition> Entries { get; }
    public MetricCoverage Coverage { get; }

    public static MetricCatalog LoadEmbedded() => Embedded.Value;

    public MetricDefinition? Find(string id) => _metrics.GetValueOrDefault(id);

    public static MetricCatalog Parse(string json)
    {
        using var document = JsonDocument.Parse(json, new JsonDocumentOptions { AllowDuplicateProperties = false });
        if (!Schema.Value.Evaluate(document.RootElement).IsValid)
            throw new InvalidDataException("Metric catalog does not match its schema.");

        var entries = document.RootElement.Deserialize<MetricDefinition[]>(TweakCatalog.JsonOptions)!;
        var expected = Groups.SelectMany(group => Enumerable.Range(1, group.Count)
                .Select(index => (Id: string.Create(CultureInfo.InvariantCulture, $"{group.Prefix}-{index:D2}"), group.Area)))
            .Concat([("HW-01", "system"), ("HW-02", "gpu"), ("HW-03", "system")]);
        if (!entries.Select(entry => (entry.Id, entry.Area)).ToHashSet().SetEquals(expected))
            throw new InvalidDataException("Metric catalog contains a missing, duplicate or misplaced metric ID.");

        foreach (var entry in entries)
        {
            if (Blank(entry.Name) || string.IsNullOrWhiteSpace(entry.Source) || string.IsNullOrWhiteSpace(entry.Unit) ||
                (entry.State == MetricState.Declared ? entry.DeclaredReason is null || Blank(entry.DeclaredReason)
                    : string.IsNullOrWhiteSpace(entry.Collector) || !entry.TargetStates.Contains(entry.State)))
                throw new InvalidDataException($"Incomplete metric metadata for {entry.Id}.");
        }
        return new MetricCatalog(entries);
    }

    private static bool Blank(LocalizedMetricText value) =>
        string.IsNullOrWhiteSpace(value.Portuguese) || string.IsNullOrWhiteSpace(value.English);

    private static string ReadResource(string name)
    {
        using var stream = typeof(MetricCatalog).Assembly.GetManifestResourceStream($"Data.{name}")
            ?? throw new InvalidDataException($"Missing metric resource '{name}'.");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }
}
