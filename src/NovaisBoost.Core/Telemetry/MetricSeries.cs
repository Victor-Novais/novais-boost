namespace NovaisBoost.Core.Telemetry;

public enum MetricQuality { Measured, Estimated, Unavailable }

public sealed record MetricSample(string MetricId, DateTimeOffset Timestamp, double? Value, string Source,
    MetricQuality Quality = MetricQuality.Measured, string? Dimension = null, string? Text = null);

public sealed record MetricStatistics(int Count, double Mean, double Minimum, double Maximum,
    double P50, double P95, double P99, double P999, double StandardDeviation);

/// <summary>Retains the most recent inserted samples for one metric and dimension.</summary>
public sealed class MetricSeries
{
    private readonly MetricSample[] _samples;
    private int _next;

    public MetricSeries(int capacity)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(capacity);
        _samples = new MetricSample[capacity];
    }

    public int Count { get; private set; }

    public void Add(MetricSample sample)
    {
        _samples[_next] = sample;
        _next = (_next + 1) % _samples.Length;
        Count = Math.Min(Count + 1, _samples.Length);
    }

    public MetricSample[] Snapshot()
    {
        var result = new MetricSample[Count];
        var first = Count == _samples.Length ? _next : 0;
        var firstLength = Math.Min(Count, _samples.Length - first);
        Array.Copy(_samples, first, result, 0, firstLength);
        Array.Copy(_samples, 0, result, firstLength, Count - firstLength);
        return result;
    }

    public MetricStatistics? Summarize()
    {
        var values = Snapshot().Where(sample => sample.Quality != MetricQuality.Unavailable)
            .Select(sample => sample.Value).OfType<double>().Where(double.IsFinite).Order().ToArray();
        if (values.Length == 0)
            return null;
        var mean = values.Average();
        var variance = values.Average(value => (value - mean) * (value - mean));
        return new(values.Length, mean, values[0], values[^1], FrameAnalysis.Percentile(values, 0.5),
            FrameAnalysis.Percentile(values, 0.95), FrameAnalysis.Percentile(values, 0.99),
            FrameAnalysis.Percentile(values, 0.999), Math.Sqrt(variance));
    }
}
