using System.Globalization;

namespace NovaisBoost.Core;

// ---------------------------------------------------------------- Frame statistics (F7, F12)

/// <summary>What limits the frame rate, from PresentMon's per-frame busy times.</summary>
/// <remarks>Gpu: the GPU is busy almost the whole frame. CpuOrSystem: the GPU waits for the CPU, the driver or the OS.
/// FrameLimit: both are mostly idle (FPS cap, V-Sync). Unknown: the capture has no GPU busy data.</remarks>
public enum Bottleneck { Unknown, Gpu, CpuOrSystem, FrameLimit }

/// <summary>One frame from PresentMon. Busy and latency values are null when the column is missing or "NA".</summary>
/// <param name="Displayed">False when PresentMon tracked display and the frame never reached the screen; null without display data.</param>
/// <param name="DisplayLatencyMs">Frame start to screen: DisplayLatency (--v2_metrics) or MsCPUBusy + MsUntilDisplayed.</param>
public sealed record FrameSample(double FrameTimeMs, double? CpuBusyMs = null, double? GpuBusyMs = null,
    double? PcLatencyMs = null, double? ClickToPhotonMs = null)
{
    public double? CpuWaitMs { get; init; }
    public double? GpuLatencyMs { get; init; }
    public double? GpuTimeMs { get; init; }
    public double? GpuWaitMs { get; init; }
    public double? VideoBusyMs { get; init; }
    public double? AnimationErrorMs { get; init; }
    public double? DisplayLatencyMs { get; init; }
    public double? AllInputToPhotonMs { get; init; }
    public bool? Displayed { get; init; }
    public string? FrameType { get; init; }
    public string? PresentMode { get; init; }
    public bool? AllowsTearing { get; init; }
}

public sealed record StutterCounts(int Mild, int Moderate, int Severe, double ThresholdMs)
{
    public int Total => Mild + Moderate + Severe;
}

/// <param name="GpuBusyPercent">Median GPU busy time as a share of the median frame time.</param>
/// <param name="AveragePcLatencyMs">PC latency (input to display), only reported by games with NVIDIA Reflex or similar markers.</param>
public sealed record FrameStats(int Frames, double DurationSeconds, double AverageFps, double OnePercentLowFps,
    double PointOnePercentLowFps, double AverageFrameTimeMs, double P99FrameTimeMs, int Stutters,
    Bottleneck Bottleneck = Bottleneck.Unknown, double? GpuBusyPercent = null, double? CpuBusyPercent = null,
    double? AveragePcLatencyMs = null, double? AverageClickToPhotonMs = null,
    double? OnePercentLowPercentileFps = null, double? PointOnePercentLowPercentileFps = null, StutterCounts? StutterBreakdown = null)
{
    // Retain the original properties for older JSON files and callers.
    public double OnePercentLowSlowestAverageFps => OnePercentLowFps;
    public double PointOnePercentLowSlowestAverageFps => PointOnePercentLowFps;
}

/// <param name="Timeline">Frame times downsampled for charts (slowest frame of each bucket, so spikes stay visible).</param>
public sealed record BenchmarkRun(string Label, string Game, DateTimeOffset CapturedAt, FrameStats Stats, LatencySample? Latency,
    double[]? Timeline = null, IReadOnlyList<Telemetry.MetricSample>? Telemetry = null, FrameInsights? Insights = null,
    NetworkDuringCapture? Network = null, IReadOnlyList<FrameSpikeAttribution>? SpikeAttributions = null);

/// <summary>Per-process CPU and I/O sampled during capture. It is temporal correlation, not causal proof.</summary>
public sealed record ProcessActivitySample(double OffsetSeconds, string Process, double CpuPercent, double? IoBytesPerSecond);

/// <summary>Most likely process observed near one frame-time spike, based on sampled CPU and I/O activity.</summary>
public sealed record FrameSpikeAttribution(int FrameIndex, double OffsetSeconds, double FrameTimeMs, string? Process,
    double? CpuPercent, double? IoBytesPerSecond);

public static class FrameAnalysis
{
    /// <summary>A stutter is a frame slower than this multiple of the median frame time.</summary>
    public const double StutterFactor = 2;
    public const double DefaultStutterMinimumMs = 8;

    /// <summary>GPU busy for at least this share of the frame time means the game is limited by the GPU.</summary>
    public const double GpuBoundShare = 0.90;

    /// <summary>CPU and GPU both busy for less than this share of the frame time means an FPS cap or V-Sync.</summary>
    public const double IdleShare = 0.75;

    private static readonly string[] FrameTimeColumns = ["MsBetweenPresents", "FrameTime", "msBetweenPresents"];
    private static readonly string[] CpuBusyColumns = ["MsCPUBusy", "CPUBusy"];
    private static readonly string[] GpuBusyColumns = ["MsGPUBusy", "GPUBusy", "msGPUActive"];
    private static readonly string[] PcLatencyColumns = ["MsPCLatency", "PCLatency"];
    private static readonly string[] ClickToPhotonColumns = ["MsClickToPhotonLatency", "ClickToPhotonLatency"];
    private static readonly string[] CpuWaitColumns = ["MsCPUWait", "CPUWait"];
    private static readonly string[] GpuLatencyColumns = ["MsGPULatency", "GPULatency"];
    private static readonly string[] GpuTimeColumns = ["MsGPUTime", "GPUTime"];
    private static readonly string[] GpuWaitColumns = ["MsGPUWait", "GPUWait"];
    private static readonly string[] VideoBusyColumns = ["MsVideoBusy", "VideoBusy"];
    private static readonly string[] AnimationErrorColumns = ["MsAnimationError", "AnimationError"];
    private static readonly string[] AllInputColumns = ["MsAllInputToPhotonLatency", "AllInputToPhotonLatency"];
    private static readonly string[] UntilDisplayedColumns = ["MsUntilDisplayed"];
    private static readonly string[] DisplayLatencyColumns = ["DisplayLatency", "MsDisplayLatency"];
    private static readonly string[] DisplayedTimeColumns = ["DisplayedTime", "MsDisplayedTime", "MsBetweenDisplayChange"];

    /// <summary>"1% low" is the average FPS of the slowest 1% of frames.</summary>
    public static FrameStats Compute(IReadOnlyList<double> frameTimesMs, double stutterMinimumMs = DefaultStutterMinimumMs) =>
        Compute(frameTimesMs.Select(time => new FrameSample(time)).ToArray(), stutterMinimumMs);

    public static FrameStats Compute(IReadOnlyList<FrameSample> frames, double stutterMinimumMs = DefaultStutterMinimumMs)
    {
        if (stutterMinimumMs < 0 || !double.IsFinite(stutterMinimumMs))
            throw new ArgumentOutOfRangeException(nameof(stutterMinimumMs));
        var validFrames = frames.Where(frame => frame.FrameTimeMs > 0 && double.IsFinite(frame.FrameTimeMs)).ToArray();
        if (validFrames.Length < 10)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.00243086c0efe43b"));

        var valid = validFrames.Select(frame => frame.FrameTimeMs).ToArray();
        var sorted = valid.Order().ToArray();
        double SlowestAverage(double fraction) => sorted.Skip(sorted.Length - Math.Max(1, (int)(sorted.Length * fraction))).Average();
        var median = Median(sorted);
        var total = valid.Sum();
        var threshold = Math.Max(median * StutterFactor, median + stutterMinimumMs);
        var stutters = new StutterCounts(valid.Count(time => time > threshold && time <= threshold * 1.5),
            valid.Count(time => time > threshold * 1.5 && time <= threshold * 2), valid.Count(time => time > threshold * 2), threshold);

        var gpuShare = Share(validFrames, frame => frame.GpuBusyMs, median);
        var cpuShare = Share(validFrames, frame => frame.CpuBusyMs, median);
        var bottleneck = gpuShare switch
        {
            null => Bottleneck.Unknown,
            >= GpuBoundShare => Bottleneck.Gpu,
            < IdleShare when cpuShare < IdleShare => Bottleneck.FrameLimit,
            _ => Bottleneck.CpuOrSystem
        };

        return new FrameStats(
            valid.Length, total / 1000, 1000 * valid.Length / total,
            1000 / SlowestAverage(0.01), 1000 / SlowestAverage(0.001),
            total / valid.Length, Percentile(sorted, 0.99),
            stutters.Total,
            bottleneck, gpuShare * 100, cpuShare * 100,
            AverageOf(validFrames, frame => frame.PcLatencyMs), AverageOf(validFrames, frame => frame.ClickToPhotonMs),
            1000 / Percentile(sorted, 0.99), 1000 / Percentile(sorted, 0.999), stutters);
    }

    /// <summary>Drops the first seconds of a capture (loading, shader compilation, camera moving into place).</summary>
    public static IReadOnlyList<FrameSample> SkipWarmup(IReadOnlyList<FrameSample> frames, double seconds)
    {
        var elapsed = 0d;
        var index = 0;
        while (index < frames.Count && elapsed < seconds * 1000)
            elapsed += Math.Max(0, frames[index++].FrameTimeMs);
        return frames.Skip(index).ToArray();
    }

    /// <summary>Reads frame times from a PresentMon CSV (1.x "MsBetweenPresents" or 2.x "FrameTime").</summary>
    public static IReadOnlyList<double> ReadPresentMonCsv(TextReader reader) =>
        ReadPresentMonFrames(reader).Select(frame => frame.FrameTimeMs).ToArray();

    /// <summary>
    /// Reads per-frame data from a PresentMon CSV. Accepts 2.6 names (MsBetweenPresents, MsCPUBusy, MsGPUBusy,
    /// MsPCLatency, MsClickToPhotonLatency), older 2.x names (FrameTime, CPUBusy, GPUBusy...) and 1.x (msGPUActive).
    /// </summary>
    public static IReadOnlyList<FrameSample> ReadPresentMonFrames(TextReader reader)
    {
        var header = reader.ReadLine()?.Split(',').Select(name => name.Trim()).ToArray()
            ?? throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.cc350089fb1a658a"));
        int Find(string[] names) => Array.FindIndex(header, name => names.Contains(name, StringComparer.Ordinal));
        var frameColumn = Find(FrameTimeColumns);
        if (frameColumn < 0)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.927c0568814452b6"));
        var (cpu, gpu, pcLatency, click) = (Find(CpuBusyColumns), Find(GpuBusyColumns), Find(PcLatencyColumns), Find(ClickToPhotonColumns));
        var (cpuWait, gpuLatency, gpuTime, gpuWait) = (Find(CpuWaitColumns), Find(GpuLatencyColumns), Find(GpuTimeColumns), Find(GpuWaitColumns));
        var (video, animation, allInput) = (Find(VideoBusyColumns), Find(AnimationErrorColumns), Find(AllInputColumns));
        var (untilDisplayed, displayLatency, displayedTime) = (Find(UntilDisplayedColumns), Find(DisplayLatencyColumns), Find(DisplayedTimeColumns));
        var (frameType, presentMode, tearing) = (Find(["FrameType"]), Find(["PresentMode"]), Find(["AllowsTearing"]));
        var displayColumn = untilDisplayed >= 0 ? untilDisplayed : displayedTime;

        var frames = new List<FrameSample>();
        while (reader.ReadLine() is { } line)
        {
            var fields = line.Split(',');
            double? Value(int column) => column >= 0 && column < fields.Length &&
                double.TryParse(fields[column], NumberStyles.Float, CultureInfo.InvariantCulture, out var value) && double.IsFinite(value)
                    ? value : null;
            string? Text(int column) => column >= 0 && column < fields.Length && fields[column].Trim() is { Length: > 0 } text &&
                text != "NA" ? text : null;
            if (Value(frameColumn) is not { } frameTime)
                continue;
            var cpuBusy = Value(cpu);
            frames.Add(new FrameSample(frameTime, cpuBusy, Value(gpu), Value(pcLatency), Value(click))
            {
                CpuWaitMs = Value(cpuWait), GpuLatencyMs = Value(gpuLatency), GpuTimeMs = Value(gpuTime), GpuWaitMs = Value(gpuWait),
                VideoBusyMs = Value(video), AnimationErrorMs = Value(animation), AllInputToPhotonMs = Value(allInput),
                DisplayLatencyMs = Value(displayLatency) ?? (Value(untilDisplayed) is { } until && cpuBusy is { } busy ? busy + until : null),
                Displayed = displayColumn < 0 ? null : Value(displayColumn) is not null,
                FrameType = Text(frameType), PresentMode = Text(presentMode),
                AllowsTearing = Text(tearing) switch { "1" => true, "0" => false, _ => null }
            });
        }
        return frames;
    }

    /// <summary>Reduces frame times to at most <paramref name="points"/> values, keeping the slowest frame of each bucket.</summary>
    public static double[] Downsample(IReadOnlyList<double> frameTimesMs, int points)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(points);
        if (frameTimesMs.Count <= points)
            return frameTimesMs.ToArray();
        var result = new double[points];
        for (var bucket = 0; bucket < points; bucket++)
        {
            var start = (int)((long)bucket * frameTimesMs.Count / points);
            var end = (int)((long)(bucket + 1) * frameTimesMs.Count / points);
            var slowest = 0d;
            for (var index = start; index < end; index++)
                slowest = Math.Max(slowest, frameTimesMs[index]);
            result[bucket] = slowest;
        }
        return result;
    }

    /// <summary>Text chart of frame times (taller bar = slower frame), for the terminal.</summary>
    public static string Sparkline(IReadOnlyList<double> frameTimesMs, int width)
    {
        const string bars = "▁▂▃▄▅▆▇█";
        var values = Downsample(frameTimesMs, width);
        if (values.Length == 0)
            return "";
        var (min, max) = (values.Min(), values.Max());
        return string.Concat(values.Select(value =>
            bars[max - min < 1e-9 ? 0 : (int)Math.Round((value - min) / (max - min) * (bars.Length - 1))]));
    }

    public static double ChangePercent(double before, double after) => before == 0 ? 0 : (after - before) / before * 100;

    internal static double Median(IReadOnlyList<double> sorted) => Percentile(sorted, 0.5);

    internal static double Percentile(IReadOnlyList<double> sorted, double fraction)
    {
        var position = fraction * (sorted.Count - 1);
        var lower = (int)Math.Floor(position);
        var upper = Math.Min(sorted.Count - 1, lower + 1);
        return sorted[lower] + (sorted[upper] - sorted[lower]) * (position - lower);
    }

    private static double? Share(FrameSample[] frames, Func<FrameSample, double?> busy, double medianFrameTime)
    {
        var values = frames.Select(busy).OfType<double>().Where(value => value >= 0).Order().ToArray();
        return values.Length < 10 || medianFrameTime <= 0 ? null : Median(values) / medianFrameTime;
    }

    private static double? AverageOf(FrameSample[] frames, Func<FrameSample, double?> value)
    {
        var values = frames.Select(value).OfType<double>().Where(item => item > 0).ToArray();
        return values.Length == 0 ? null : values.Average();
    }
}

// ---------------------------------------------------------------- Statistical session (F12)

public enum BenchmarkMetric { AverageFps, OnePercentLowFps, PointOnePercentLowFps, P99FrameTimeMs, OnePercentLowPercentileFps, PointOnePercentLowPercentileFps }

/// <summary>RealGain: the 95% interval is entirely on the "better" side. Worse: entirely on the "worse" side. Otherwise noise.</summary>
public enum Verdict { RealGain, WithinNoise, Worse }

public sealed record MetricSummary(double Mean, double StdDev, int Count);

/// <param name="ChangePercent">Change of the mean (after vs. before), in %. Positive = higher value after.</param>
/// <param name="CiLowPercent">Lower bound of the 95% bootstrap confidence interval of the change, in %.</param>
/// <param name="EffectSize">Cohen's d (difference of means over the pooled standard deviation); null when both sides have no spread.</param>
public sealed record MetricComparison(BenchmarkMetric Metric, MetricSummary Before, MetricSummary After,
    double ChangePercent, double CiLowPercent, double CiHighPercent, double? EffectSize, Verdict Verdict);

public sealed record SessionResult(IReadOnlyList<MetricComparison> Metrics, Verdict Overall)
{
    public GainIndexResult? GainIndex { get; init; }

    public MetricComparison this[BenchmarkMetric metric] => Metrics.Single(item => item.Metric == metric);
}

/// <summary>
/// Before × after comparison over several benchmark rounds. Each round is one capture (warm-up already removed);
/// the bootstrap resamples whole rounds, because frames inside one round are not independent.
/// </summary>
public static class BenchmarkSession
{
    public const int MinRounds = 3;
    public const int MaxRounds = 5;
    public const double WarmupSeconds = 10;
    public const int Resamples = 10_000;

    /// <summary>A change smaller than this (in %) is never called a gain or a loss, even when consistent.</summary>
    public const double MinimumEffectPercent = 1;

    public static SessionResult Evaluate(IReadOnlyList<FrameStats> before, IReadOnlyList<FrameStats> after, int? seed = null)
    {
        foreach (var (side, rounds) in new[] { ("antes", before), ("depois", after) })
            if (rounds.Count is < MinRounds or > MaxRounds)
                throw new ArgumentException(global::NovaisBoost.Core.Strings.T("legacy.f8144e19377ace82", side, MinRounds, MaxRounds, rounds.Count));

        var random = seed is { } value ? new Random(value) : new Random();
        var metrics = Enum.GetValues<BenchmarkMetric>()
            .Where(metric => before.Concat(after).All(stats => ReadOptional(stats, metric).HasValue))
            .Select(metric => Compare(metric, before.Select(stats => Read(stats, metric)).ToArray(),
                after.Select(stats => Read(stats, metric)).ToArray(), random))
            .ToArray();

        // The verdict uses the two metrics players feel: average FPS and 1% low. Any proven loss wins over a gain.
        var key = metrics.Where(item => item.Metric is BenchmarkMetric.AverageFps or BenchmarkMetric.OnePercentLowFps).ToArray();
        var overall = key.Any(item => item.Verdict == Verdict.Worse) ? Verdict.Worse
            : key.Any(item => item.Verdict == Verdict.RealGain) ? Verdict.RealGain
            : Verdict.WithinNoise;
        GainIndexResult? gainIndex = null;
        if (before.Count == after.Count && before.Concat(after).All(HasGainInputs))
            gainIndex = GainIndexAnalysis.Evaluate(before.Zip(after, (oldRound, newRound) =>
                new GainIndexRound(oldRound, newRound)).ToArray(), seed);
        if (gainIndex is { } composite && overall != Verdict.Worse)
            overall = composite.IsUnstable || composite.Verdict == Verdict.WithinNoise ? Verdict.WithinNoise : composite.Verdict;
        return new SessionResult(metrics, overall) { GainIndex = gainIndex };
    }

    private static bool HasGainInputs(FrameStats stats) => double.IsFinite(stats.AverageFps) && stats.AverageFps > 0 &&
        double.IsFinite(stats.OnePercentLowFps) && stats.OnePercentLowFps > 0 &&
        stats.AveragePcLatencyMs is { } latency && double.IsFinite(latency) && latency > 0;

    public static MetricComparison Compare(BenchmarkMetric metric, IReadOnlyList<double> before, IReadOnlyList<double> after, Random random)
    {
        if (before.Count == 0 || after.Count == 0)
            throw new ArgumentException(global::NovaisBoost.Core.Strings.T("legacy.36ab525b802a57b7"));
        var (beforeSummary, afterSummary) = (Summarize(before), Summarize(after));
        var change = FrameAnalysis.ChangePercent(beforeSummary.Mean, afterSummary.Mean);

        var changes = new double[Resamples];
        for (var sample = 0; sample < Resamples; sample++)
            changes[sample] = FrameAnalysis.ChangePercent(ResampledMean(before, random), ResampledMean(after, random));
        Array.Sort(changes);
        var (low, high) = (FrameAnalysis.Percentile(changes, 0.025), FrameAnalysis.Percentile(changes, 0.975));

        var higherIsBetter = HigherIsBetter(metric);
        var better = higherIsBetter ? low > 0 : high < 0;
        var worse = higherIsBetter ? high < 0 : low > 0;
        var meaningful = Math.Abs(change) >= MinimumEffectPercent;
        var verdict = meaningful && better ? Verdict.RealGain : meaningful && worse ? Verdict.Worse : Verdict.WithinNoise;

        var pooled = Math.Sqrt((Math.Pow(beforeSummary.StdDev, 2) + Math.Pow(afterSummary.StdDev, 2)) / 2);
        double? effect = pooled > 1e-12 ? (afterSummary.Mean - beforeSummary.Mean) / pooled : null;
        return new MetricComparison(metric, beforeSummary, afterSummary, change, low, high, effect, verdict);
    }

    public static bool HigherIsBetter(BenchmarkMetric metric) => metric != BenchmarkMetric.P99FrameTimeMs;

    public static string Name(BenchmarkMetric metric) => metric switch
    {
        BenchmarkMetric.AverageFps => global::NovaisBoost.Core.Strings.T("legacy.79ad83ecbae94192"),
        BenchmarkMetric.OnePercentLowFps => Strings.T("benchmark.low1Average"),
        BenchmarkMetric.PointOnePercentLowFps => Strings.T("benchmark.low01Average"),
        BenchmarkMetric.OnePercentLowPercentileFps => Strings.T("benchmark.low1Percentile"),
        BenchmarkMetric.PointOnePercentLowPercentileFps => Strings.T("benchmark.low01Percentile"),
        _ => "Frametime p99 (ms)"
    };

    public static string Describe(Verdict verdict) => verdict switch
    {
        Verdict.RealGain => "Ganho real",
        Verdict.Worse => "Piorou",
        _ => global::NovaisBoost.Core.Strings.T("legacy.57d3491904cdab89")
    };

    public static double Read(FrameStats stats, BenchmarkMetric metric) => ReadOptional(stats, metric) ??
        throw new InvalidOperationException(Strings.T("benchmark.metricUnavailable"));

    private static double? ReadOptional(FrameStats stats, BenchmarkMetric metric) => metric switch
    {
        BenchmarkMetric.AverageFps => stats.AverageFps,
        BenchmarkMetric.OnePercentLowFps => stats.OnePercentLowFps,
        BenchmarkMetric.PointOnePercentLowFps => stats.PointOnePercentLowFps,
        BenchmarkMetric.OnePercentLowPercentileFps => stats.OnePercentLowPercentileFps,
        BenchmarkMetric.PointOnePercentLowPercentileFps => stats.PointOnePercentLowPercentileFps,
        _ => stats.P99FrameTimeMs
    };

    public static MetricSummary Summarize(IReadOnlyList<double> values)
    {
        var mean = values.Average();
        var variance = values.Count < 2 ? 0 : values.Sum(value => Math.Pow(value - mean, 2)) / (values.Count - 1);
        return new MetricSummary(mean, Math.Sqrt(variance), values.Count);
    }

    private static double ResampledMean(IReadOnlyList<double> values, Random random)
    {
        var sum = 0d;
        for (var index = 0; index < values.Count; index++)
            sum += values[random.Next(values.Count)];
        return sum / values.Count;
    }

}

// ---------------------------------------------------------------- DPC/ISR load (F3)

/// <summary>
/// DPC/ISR load from performance counters: share of CPU time (%), not the latency of each call.
/// Per-driver latency in µs comes from the ETW trace (<see cref="KernelLatencyAnalysis"/>).
/// </summary>
/// <param name="DpcPercent">Average share of CPU time spent in deferred procedure calls.</param>
/// <param name="TimerResolutionMs">Current global timer resolution.</param>
public sealed record LatencySample(double DpcPercent, double DpcPeakPercent, double InterruptPercent,
    double InterruptPeakPercent, double DpcPerSecond, double InterruptsPerSecond, double TimerResolutionMs);

public static class LatencyRules
{
    public static IReadOnlyList<Finding> Evaluate(LatencySample sample)
    {
        var findings = new List<Finding>();
        if (sample.DpcPeakPercent >= 5 || sample.DpcPercent >= 2)
            findings.Add(new Finding("dpc-high", sample.DpcPeakPercent >= 10 ? Severity.Critical : Severity.Warning,
                global::NovaisBoost.Core.Strings.T("legacy.3fa1e595cd22adf2", sample.DpcPercent, sample.DpcPeakPercent),
                global::NovaisBoost.Core.Strings.T("legacy.b3576e9e0024d79a"),
                global::NovaisBoost.Core.Strings.T("legacy.89d84934b87ca681")));
        if (sample.InterruptPeakPercent >= 5 || sample.InterruptPercent >= 2)
            findings.Add(new Finding("isr-high", Severity.Warning,
                global::NovaisBoost.Core.Strings.T("legacy.3dfba10ff65e7e11", sample.InterruptPercent, sample.InterruptPeakPercent),
                global::NovaisBoost.Core.Strings.T("legacy.3c5179d6681bb3df"), global::NovaisBoost.Core.Strings.T("legacy.584dfa0e55ab809c")));
        return findings;
    }
}
