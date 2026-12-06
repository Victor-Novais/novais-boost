using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

/// <summary>A matched before/after capture from one benchmark round.</summary>
public sealed record GainIndexRound(FrameStats Before, FrameStats After);

/// <param name="Index">Geometric mean of FPS, 1% low and inverse PC-latency ratios; 1.0 means unchanged.</param>
/// <param name="ChangePercent">Measured change from 1.0, in percent.</param>
/// <param name="CiLowPercent">Lower 95% bootstrap bound of the measured change.</param>
/// <param name="CiHighPercent">Upper 95% bootstrap bound of the measured change.</param>
/// <param name="RoundIndices">One geometric index for each paired round, retained for GN-02 stability.</param>
public sealed record GainIndexResult(double Index, double ChangePercent, double CiLowPercent, double CiHighPercent,
    Verdict Verdict, IReadOnlyList<double> RoundIndices, double CoefficientOfVariationPercent, bool IsUnstable);

/// <summary>Combines paired, same-PC captures. The bootstrap resamples whole rounds, never individual frames.</summary>
public static class GainIndexAnalysis
{
    public static bool CanPresentNumericGain(MetricComparison metric, GainIndexResult? gainIndex) =>
        gainIndex?.IsUnstable != true && gainIndex?.Verdict != Verdict.WithinNoise && metric.Verdict != Verdict.WithinNoise;

    public static GainIndexResult Evaluate(IReadOnlyList<GainIndexRound> rounds, int? seed = null)
    {
        if (rounds.Count is < BenchmarkSession.MinRounds or > BenchmarkSession.MaxRounds)
            throw new ArgumentException(Strings.T("gain.badRounds", BenchmarkSession.MinRounds, BenchmarkSession.MaxRounds, rounds.Count), nameof(rounds));

        var logRatios = rounds.Select((round, index) => LogRatio(round, index + 1)).ToArray();
        var roundIndices = logRatios.Select(ToIndex).ToArray();
        var index = ToIndex(logRatios.Average());
        var coefficientOfVariation = CoefficientOfVariation(roundIndices);
        var changes = new double[BenchmarkSession.Resamples];
        var random = seed is { } value ? new Random(value) : new Random();
        for (var sample = 0; sample < changes.Length; sample++)
        {
            var sum = 0d;
            for (var round = 0; round < logRatios.Length; round++)
                sum += logRatios[random.Next(logRatios.Length)];
            changes[sample] = ToPercent(ToIndex(sum / logRatios.Length));
        }
        Array.Sort(changes);
        var change = ToPercent(index);
        var low = FrameAnalysis.Percentile(changes, 0.025);
        var high = FrameAnalysis.Percentile(changes, 0.975);
        var verdict = low > 0 ? Verdict.RealGain : high < 0 ? Verdict.Worse : Verdict.WithinNoise;
        return new(index, change, low, high, verdict, Array.AsReadOnly(roundIndices), coefficientOfVariation,
            coefficientOfVariation > 3.0 + 1e-9);
    }

    public static MetricSample Sample(GainIndexResult result, DateTimeOffset timestamp) =>
        new("GN-01", timestamp, result.Index,
            "PresentMon paired before/after rounds; geometric mean of average FPS, 1% low FPS, and inverse PC latency; 95% round bootstrap",
            MetricQuality.Measured, "benchmark-gain-index");

    public static MetricSample StabilitySample(GainIndexResult result, DateTimeOffset timestamp) =>
        new("GN-02", timestamp, result.CoefficientOfVariationPercent,
            "Sample coefficient of variation of per-round GN-01 indices",
            MetricQuality.Measured, "benchmark-gain-index");

    public static string Describe(GainIndexResult result)
    {
        if (result.IsUnstable || result.CoefficientOfVariationPercent > 3.0 + 1e-9)
            return Strings.T("gain.unstable", result.CoefficientOfVariationPercent);
        if (result.CiLowPercent > 0 && result.ChangePercent > 0)
            return Strings.T("problems.measuredGain", result.ChangePercent, result.CiLowPercent, result.CiHighPercent);
        if (result.CiHighPercent < 0 && result.ChangePercent < 0)
            return Strings.T("problems.measuredLoss", result.ChangePercent, result.CiLowPercent, result.CiHighPercent);
        return Strings.T("problems.noProvenGain");
    }

    public static string DescribeStability(GainIndexResult result) =>
        Strings.T(result.IsUnstable ? "gain.unstable" : "gain.stable", result.CoefficientOfVariationPercent);

    private static double CoefficientOfVariation(double[] values)
    {
        var scale = values.Max();
        var normalizedMean = values.Average(value => value / scale);
        var squaredDeviations = values.Sum(value => Math.Pow(value / scale - normalizedMean, 2));
        var coefficient = Math.Sqrt(squaredDeviations / (values.Length - 1)) / normalizedMean * 100;
        if (!double.IsFinite(coefficient))
            throw new ArgumentException(Strings.T("gain.invalidRange"), nameof(values));
        return coefficient;
    }

    private static double LogRatio(GainIndexRound round, int number)
    {
        var before = round.Before;
        var after = round.After;
        var beforeLatency = before.AveragePcLatencyMs;
        var afterLatency = after.AveragePcLatencyMs;
        if (!PositiveFinite(before.AverageFps) || !PositiveFinite(after.AverageFps) ||
            !PositiveFinite(before.OnePercentLowFps) || !PositiveFinite(after.OnePercentLowFps) ||
            beforeLatency is not { } oldLatency || afterLatency is not { } newLatency ||
            !PositiveFinite(oldLatency) || !PositiveFinite(newLatency))
            throw new ArgumentException(Strings.T("gain.invalidRound", number), nameof(round));

        var logRatio = (Math.Log(after.AverageFps) - Math.Log(before.AverageFps) +
            Math.Log(after.OnePercentLowFps) - Math.Log(before.OnePercentLowFps) +
            Math.Log(oldLatency) - Math.Log(newLatency)) / 3;
        if (!double.IsFinite(logRatio))
            throw new ArgumentException(Strings.T("gain.invalidRound", number), nameof(round));
        return logRatio;
    }

    private static bool PositiveFinite(double value) => double.IsFinite(value) && value > 0;

    private static double ToIndex(double logIndex)
    {
        var index = Math.Exp(logIndex);
        if (!double.IsFinite(index) || index <= 0)
            throw new ArgumentException(Strings.T("gain.invalidRange"), nameof(logIndex));
        return index;
    }

    private static double ToPercent(double index) => (index - 1) * 100;
}
