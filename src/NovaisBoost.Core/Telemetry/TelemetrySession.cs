using System.Globalization;

namespace NovaisBoost.Core.Telemetry;

public sealed record MetricSeriesReport(string MetricId, string? Dimension, MetricSample? Latest, MetricStatistics? Statistics);

/// <summary>A bounded collection window. All sources share the same clock and series limits.</summary>
public sealed class TelemetrySession
{
    private readonly MetricCatalog _catalog;
    private readonly int _capacity;
    private readonly int _seriesLimit;
    private readonly object _gate = new();
    private readonly Dictionary<(string Id, string? Dimension), MetricSeries> _series = [];
    private DateTimeOffset? _endedAt;

    public TelemetrySession(MetricCatalog catalog, DateTimeOffset startedAt, int capacity = 120, int seriesLimit = 512)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(seriesLimit);
        _catalog = catalog;
        _capacity = capacity;
        _seriesLimit = seriesLimit;
        StartedAt = startedAt;
    }

    public DateTimeOffset StartedAt { get; }

    public bool Record(MetricSample sample)
    {
        if (sample.Timestamp < StartedAt || _catalog.Find(sample.MetricId) is null || string.IsNullOrWhiteSpace(sample.Source) ||
            !ValidReading(sample))
            return false;

        lock (_gate)
        {
            if (_endedAt.HasValue)
                return false;
            var key = (sample.MetricId, sample.Dimension);
            if (!_series.TryGetValue(key, out var series))
            {
                if (_series.Count >= _seriesLimit)
                    return false;
                _series.Add(key, series = new MetricSeries(_capacity));
            }
            series.Add(sample);
            return true;
        }
    }

    public void Stop(DateTimeOffset endedAt)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(endedAt, StartedAt);
        lock (_gate)
            _endedAt ??= endedAt;
    }

    public IReadOnlyList<MetricSeriesReport> Report(bool includeStatistics = true)
    {
        lock (_gate)
            return _series.OrderBy(item => item.Key.Id, StringComparer.Ordinal).ThenBy(item => item.Key.Dimension, StringComparer.Ordinal)
                .Select(item => new MetricSeriesReport(item.Key.Id, item.Key.Dimension, item.Value.Snapshot().MaxBy(sample => sample.Timestamp),
                    includeStatistics ? item.Value.Summarize() : null)).ToArray();
    }

    public void WriteCsv(TextWriter output)
    {
        MetricSample[] samples;
        lock (_gate)
            samples = _series.Values.SelectMany(series => series.Snapshot()).ToArray();
        output.WriteLine(CsvHeader);
        foreach (var sample in samples.OrderBy(sample => sample.Timestamp))
            output.WriteLine(CsvRow(sample));
    }

    public const string CsvHeader = "metricId,timestamp,value,text,source,quality,dimension";

    public static string CsvRow(MetricSample sample) => string.Join(',', sample.MetricId,
        sample.Timestamp.ToString("O", CultureInfo.InvariantCulture), sample.Value?.ToString("R", CultureInfo.InvariantCulture),
        CsvText(sample.Text), CsvText(sample.Source), sample.Quality.ToString(), CsvText(sample.Dimension));

    private static bool ValidReading(MetricSample sample) => sample.Quality == MetricQuality.Unavailable
        ? sample.Value is null && sample.Text is null
        : sample.Value is double value ? double.IsFinite(value) && sample.Text is null : !string.IsNullOrWhiteSpace(sample.Text);

    private static string CsvText(string? value)
    {
        if (value is null)
            return "";
        if (value.TrimStart() is ['=' or '+' or '-' or '@', ..] || value is ['\t' or '\r' or '\n', ..])
            value = "'" + value;
        return $"\"{value.Replace("\"", "\"\"", StringComparison.Ordinal)}\"";
    }
}
