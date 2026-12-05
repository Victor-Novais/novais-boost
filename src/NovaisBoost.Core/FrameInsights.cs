namespace NovaisBoost.Core;

/// <summary>Frames whose time falls in [FromMs, ToMs). ToMs is null for the last, open bucket.</summary>
public sealed record FrameHistogramBucket(double FromMs, double? ToMs, int Frames, double Percent);

public sealed record FramePercentile(double Percentile, double FrameTimeMs);

/// <summary>
/// F35.6: where the time between the start of a frame and the screen goes (averages over displayed frames, ms).
/// Game = MsCPUBusy; Queue = MsGPULatency − MsCPUBusy (≥ 0); Render = MsGPUTime; Display = what remains until the screen.
/// </summary>
public sealed record LatencyBreakdown(double GameMs, double QueueMs, double RenderMs, double DisplayMs, double TotalMs,
    double? PcLatencyMs, double? ClickToPhotonMs, double? AllInputToPhotonMs, int Frames);

/// <param name="FrameTimeStdDevMs">FR-07: sample standard deviation of the frame times.</param>
/// <param name="FrameTimeCv">FR-07: standard deviation ÷ mean.</param>
/// <param name="AnimationErrorMs">FR-09: mean |MsAnimationError| when the capture has it.</param>
/// <param name="FrameTimeDeltaMeanMs">FR-09 fallback: mean |t[i] − t[i−1]|.</param>
/// <param name="DroppedFrames">FR-12: frames PresentMon tracked to display that never reached the screen.</param>
/// <param name="GeneratedFrames">Frames reported by FrameType as generated (frame generation), not by the application.</param>
/// <param name="RenderQueueMs">FR-13: mean MsGPULatency (frame start until the GPU starts it).</param>
/// <param name="RenderQueueFrames">FR-13 in frames: RenderQueueMs ÷ median frame time.</param>
public sealed record FrameInsights(double FrameTimeStdDevMs, double FrameTimeCv,
    IReadOnlyList<FrameHistogramBucket> Histogram, IReadOnlyList<FramePercentile> Percentiles,
    double? AnimationErrorMs, double FrameTimeDeltaMeanMs, double FrameTimeDeltaP95Ms,
    int? DroppedFrames, double? DroppedPercent, int? GeneratedFrames,
    double? RenderQueueMs, double? RenderQueueFrames, LatencyBreakdown? Latency,
    string? PresentMode = null, bool? AllowsTearing = null)
{
    public double? ComposedFlipPercent { get; init; }
    public int MpoStutterFrames { get; init; }

    /// <summary>Frame pacing value shown to the user: animation error when available, else the frame-to-frame change.</summary>
    public double PacingMs => AnimationErrorMs ?? FrameTimeDeltaMeanMs;
}

public static class FrameInsightAnalysis
{
    /// <summary>Bucket edges in ms: 240, 144, 120, 90, 60, 45, 30 and 20 FPS.</summary>
    public static readonly double[] HistogramEdgesMs = [0, 1000 / 240d, 1000 / 144d, 1000 / 120d, 1000 / 90d, 1000 / 60d, 1000 / 45d, 1000 / 30d, 1000 / 20d];

    public static readonly double[] CurvePercentiles = [0.01, 0.05, 0.10, 0.25, 0.50, 0.75, 0.90, 0.95, 0.99, 0.999];

    /// <summary>A queue of at least this many frames between CPU and GPU adds visible input latency.</summary>
    public const double DeepQueueFrames = 2;

    /// <summary>More than this share of frames never reaching the screen is visible as hitching or tearing gaps.</summary>
    public const double DroppedWarningPercent = 5;

    /// <summary>Frame pacing worse than this share of the median frame time is felt as uneven motion.</summary>
    public const double UnevenPacingShare = 0.15;

    /// <summary>F35.3–F35.5 rules: deep render queue, dropped frames and uneven pacing.</summary>
    public static IReadOnlyList<Finding> Evaluate(FrameInsights insights, double medianFrameTimeMs)
    {
        var findings = new List<Finding>();
        if (insights.RenderQueueFrames is >= DeepQueueFrames)
            findings.Add(new Finding("render-queue-deep", Severity.Warning, Strings.T("frames.queueTitle", insights.RenderQueueFrames.Value),
                Strings.T("frames.queueDetail", insights.RenderQueueMs!.Value), Strings.T("frames.queueAdvice"), "PresentMon MsGPULatency"));
        if (insights.DroppedPercent is >= DroppedWarningPercent)
            findings.Add(new Finding("frames-dropped", Severity.Warning, Strings.T("frames.droppedTitle", insights.DroppedPercent.Value),
                Strings.T("frames.droppedDetail", insights.DroppedFrames!.Value), Strings.T("frames.droppedAdvice"), "PresentMon MsUntilDisplayed"));
        if (medianFrameTimeMs > 0 && insights.PacingMs >= medianFrameTimeMs * UnevenPacingShare)
            findings.Add(new Finding("frame-pacing-uneven", Severity.Info, Strings.T("frames.pacingTitle", insights.PacingMs),
                Strings.T("frames.pacingDetail", 100 * insights.PacingMs / medianFrameTimeMs), Strings.T("frames.pacingAdvice"),
                insights.AnimationErrorMs is null ? "PresentMon CSV" : "PresentMon MsAnimationError"));
        if (insights.ComposedFlipPercent is >= 50)
            findings.Add(new Finding("composed-flip", Severity.Info, Strings.T("display.presentation.composed.title"),
                Strings.T("display.presentation.composed.detail", insights.ComposedFlipPercent.Value),
                Strings.T("display.presentation.composed.advice"), "PresentMon PresentMode"));
        if (insights.MpoStutterFrames > 0)
            findings.Add(new Finding("mpo-frame-stutter", Severity.Info, Strings.T("display.presentation.mpo.title"),
                Strings.T("display.presentation.mpo.detail", insights.MpoStutterFrames),
                Strings.T("display.presentation.mpo.advice"), "PresentMon PresentMode + MsBetweenPresents") { CorroboratingOnly = true });
        return findings;
    }

    public static FrameInsights Compute(IReadOnlyList<FrameSample> frames)
    {
        var valid = frames.Where(frame => frame.FrameTimeMs > 0 && double.IsFinite(frame.FrameTimeMs)).ToArray();
        if (valid.Length < 10)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.00243086c0efe43b"));
        var times = valid.Select(frame => frame.FrameTimeMs).ToArray();
        var sorted = times.Order().ToArray();
        var mean = times.Average();
        var stdDev = Math.Sqrt(times.Sum(time => (time - mean) * (time - mean)) / (times.Length - 1));
        var median = FrameAnalysis.Median(sorted);

        var histogram = new List<FrameHistogramBucket>();
        for (var index = 0; index < HistogramEdgesMs.Length; index++)
        {
            var from = HistogramEdgesMs[index];
            double? to = index + 1 < HistogramEdgesMs.Length ? HistogramEdgesMs[index + 1] : null;
            var inside = times.Count(time => time >= from && (to is not { } upper || time < upper));
            histogram.Add(new(from, to, inside, 100d * inside / times.Length));
        }
        var curve = CurvePercentiles.Select(percentile => new FramePercentile(percentile, FrameAnalysis.Percentile(sorted, percentile))).ToArray();

        var deltas = times.Zip(times.Skip(1), (previous, current) => Math.Abs(current - previous)).Order().ToArray();
        var animation = valid.Select(frame => frame.AnimationErrorMs).OfType<double>().Select(Math.Abs).ToArray();

        var tracked = valid.Where(frame => frame.Displayed.HasValue).ToArray();
        int? dropped = tracked.Length == 0 ? null : tracked.Count(frame => frame.Displayed == false);
        var typed = valid.Where(frame => frame.FrameType is not null).ToArray();
        int? generated = typed.Length == 0 ? null
            : typed.Count(frame => frame.FrameType is not ("Application" or "NotSet" or "Repeated"));

        var queue = valid.Select(frame => frame.GpuLatencyMs).OfType<double>().Where(value => value >= 0).ToArray();
        double? queueMs = queue.Length < 10 ? null : queue.Average();
        var presentModes = valid.Select(frame => frame.PresentMode).Where(mode => !string.IsNullOrWhiteSpace(mode)).ToArray();
        double? composedFlipPercent = presentModes.Length == 0 ? null
            : 100d * presentModes.Count(PresentModeClassifier.IsComposedFlip) / presentModes.Length;
        var stutterThreshold = Math.Max(median * FrameAnalysis.StutterFactor, median + FrameAnalysis.DefaultStutterMinimumMs);
        var mpoStutterFrames = valid.Count(frame => PresentModeClassifier.IsHardwareComposedIndependentFlip(frame.PresentMode) &&
            frame.FrameTimeMs > stutterThreshold);

        return new FrameInsights(stdDev, mean > 0 ? stdDev / mean : 0, histogram, curve,
            animation.Length < 10 ? null : animation.Average(), deltas.Length == 0 ? 0 : deltas.Average(),
            deltas.Length == 0 ? 0 : FrameAnalysis.Percentile(deltas, 0.95),
            dropped, dropped is { } count ? 100d * count / tracked.Length : null, generated,
            queueMs, queueMs is { } ms && median > 0 ? ms / median : null, Latency(valid),
            Mode(valid.Select(frame => frame.PresentMode)), Mode(valid.Select(frame => frame.AllowsTearing)))
        {
            ComposedFlipPercent = composedFlipPercent,
            MpoStutterFrames = mpoStutterFrames
        };
    }

    /// <summary>Averages over frames that have every column of the breakdown; null with fewer than ten such frames.</summary>
    public static LatencyBreakdown? Latency(IReadOnlyList<FrameSample> frames)
    {
        var complete = frames.Where(frame => frame.Displayed != false && frame.CpuBusyMs is >= 0 && frame.GpuLatencyMs is >= 0 &&
            frame.GpuTimeMs is >= 0 && frame.DisplayLatencyMs is >= 0).ToArray();
        if (complete.Length < 10)
            return null;
        double Average(Func<FrameSample, double> select) => complete.Average(select);
        var game = Average(frame => frame.CpuBusyMs!.Value);
        var queue = Average(frame => Math.Max(0, frame.GpuLatencyMs!.Value - frame.CpuBusyMs!.Value));
        var render = Average(frame => frame.GpuTimeMs!.Value);
        var total = Average(frame => frame.DisplayLatencyMs!.Value);
        var display = Average(frame => Math.Max(0, frame.DisplayLatencyMs!.Value - Math.Max(frame.GpuLatencyMs!.Value, frame.CpuBusyMs!.Value) -
            frame.GpuTimeMs!.Value));
        return new LatencyBreakdown(game, queue, render, display, total, AverageOf(frames, frame => frame.PcLatencyMs),
            AverageOf(frames, frame => frame.ClickToPhotonMs), AverageOf(frames, frame => frame.AllInputToPhotonMs), complete.Length);
    }

    private static double? AverageOf(IReadOnlyList<FrameSample> frames, Func<FrameSample, double?> select)
    {
        var values = frames.Select(select).OfType<double>().Where(value => value > 0).ToArray();
        return values.Length == 0 ? null : values.Average();
    }

    private static T? Mode<T>(IEnumerable<T?> values) =>
        values.Where(value => value is not null).GroupBy(value => value).OrderByDescending(group => group.Count()).Select(group => group.Key).FirstOrDefault();
}

public static class PresentModeClassifier
{
    public static bool IsComposedFlip(string? mode) => Normalize(mode) == "composedflip";

    public static bool IsHardwareComposedIndependentFlip(string? mode) => Normalize(mode) == "hardwarecomposedindependentflip";

    private static string Normalize(string? mode) => mode is null
        ? string.Empty
        : new string(mode.Where(char.IsLetterOrDigit).Select(char.ToLowerInvariant).ToArray());
}
