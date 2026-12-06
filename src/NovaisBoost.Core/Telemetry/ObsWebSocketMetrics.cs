namespace NovaisBoost.Core.Telemetry;

/// <summary>OBS counters from GetStats. Output skipped frames are aggregate and have no network/encoder attribution.</summary>
public sealed record ObsWebSocketStats(double RenderSkippedFrames, double OutputSkippedFrames);

public static class ObsWebSocketMetrics
{
    public static IEnumerable<MetricSample> Samples(ObsWebSocketStats? stats, DateTimeOffset timestamp)
    {
        if (stats is null)
            yield break;

        if (double.IsFinite(stats.RenderSkippedFrames) && stats.RenderSkippedFrames >= 0)
            yield return ExistingMetrics.Number("ST-02", timestamp, stats.RenderSkippedFrames,
                "OBS obs-websocket v5 GetStats.renderSkippedFrames", "render");
        if (double.IsFinite(stats.OutputSkippedFrames) && stats.OutputSkippedFrames >= 0)
            yield return ExistingMetrics.Number("ST-02", timestamp, stats.OutputSkippedFrames,
                "OBS obs-websocket v5 GetStats.outputSkippedFrames (encoder/rede agregados)", "output-aggregate");
    }
}
