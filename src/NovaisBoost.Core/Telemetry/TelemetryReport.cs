namespace NovaisBoost.Core.Telemetry;

/// <summary>One reading as saved in reports: what it is, the value, and where it came from.</summary>
public sealed record TelemetryRow(string Id, string Area, string Name, string Unit, double? Value, string? Text, string Source,
    MetricQuality Quality, string? Dimension);

/// <summary>F34.9: the "telemetry" section of the diagnosis JSON and of the benchmark HTML.</summary>
public static class TelemetryReport
{
    /// <summary>Keeps the latest reading per metric and dimension, in catalog order. Unknown IDs are dropped.</summary>
    public static IReadOnlyList<TelemetryRow> Rows(IEnumerable<MetricSample> samples, MetricCatalog? catalog = null)
    {
        catalog ??= MetricCatalog.LoadEmbedded();
        var order = catalog.Entries.Select((metric, index) => (metric.Id, index)).ToDictionary(item => item.Id, item => item.index, StringComparer.Ordinal);
        return samples
            .Where(sample => order.ContainsKey(sample.MetricId))
            .GroupBy(sample => (sample.MetricId, sample.Dimension))
            .Select(group => group.MaxBy(sample => sample.Timestamp)!)
            .OrderBy(sample => order[sample.MetricId]).ThenBy(sample => sample.Dimension, StringComparer.Ordinal)
            .Select(sample =>
            {
                var metric = catalog.Find(sample.MetricId)!;
                return new TelemetryRow(metric.Id, metric.Area, Strings.T(metric.Name), metric.Unit, sample.Value, sample.Text,
                    sample.Source, sample.Quality, sample.Dimension);
            })
            .ToArray();
    }
}
