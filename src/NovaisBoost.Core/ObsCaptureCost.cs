using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

/// <summary>Effect of a local OBS recording on the game's 1% low, measured with the normal benchmark bootstrap.</summary>
public sealed record ObsCaptureCostResult(SessionResult Comparison, double CostPercent,
    double CiLowCostPercent, double CiHighCostPercent, Verdict CostVerdict);

public static class ObsCaptureCostAnalysis
{
    public static ObsCaptureCostResult Evaluate(IReadOnlyList<FrameStats> obsStopped, IReadOnlyList<FrameStats> obsRecording,
        int? seed = null)
    {
        var comparison = BenchmarkSession.Evaluate(obsStopped, obsRecording, seed);
        var low = comparison[BenchmarkMetric.OnePercentLowFps];
        return new(comparison, -low.ChangePercent, -low.CiHighPercent, -low.CiLowPercent, low.Verdict);
    }

    public static MetricSample Sample(ObsCaptureCostResult result, DateTimeOffset timestamp) =>
        new("ST-03", timestamp, result.CostPercent,
            "PresentMon local OBS recording vs stopped; BenchmarkSession 1% low; 3-5 rounds; 95% bootstrap CI",
            MetricQuality.Measured, "obs-recording-one-percent-low");
}
