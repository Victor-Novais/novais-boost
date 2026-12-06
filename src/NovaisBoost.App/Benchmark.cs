using System.Diagnostics;
using System.Globalization;
using System.Text.Json.Serialization;
using System.Text.Json;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App;

internal static class ReportStore
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static string SaveDiagnostic(AppServices app, HardwareSnapshot pc, DiagnosticReport report)
    {
        var directory = Path.Combine(app.DataDirectory, "reports");
        Directory.CreateDirectory(directory);
        report = DiagnosticHistoryStore.Record(directory, pc.CapturedAt, report, app.Log);
        var path = Path.Combine(directory, $"diagnostico-{DateTime.Now:yyyyMMdd-HHmmss}.json");
        var problemsFound = ProblemsFound.Build(report, ProblemsFound.LocalMeasurements(app.LocalEvidence),
            DiagnosticView.CommunityGains(app, pc));
        File.WriteAllText(path, JsonSerializer.Serialize(new { pc, report, problemsFound }, Json));
        app.Log.Info($"Relatório de diagnóstico salvo em {path}.");
        return path;
    }
}

internal interface IBenchmarkCaptureSystem
{
    string Record(ProcessStartInfo info, TimeSpan timeout, string csv);
    LatencySample MeasureLatency(TimeSpan duration, CancellationToken cancel);

    /// <summary>One ICMP echo every half second while the frames are captured (F37.5); empty for fakes that do not measure.</summary>
    IReadOnlyList<NetworkProbeSample> MeasureNetwork(TimeSpan duration, CancellationToken cancel) => [];

    /// <summary>Read-only per-process CPU and I/O polling during capture; empty for fakes that do not sample.</summary>
    IReadOnlyList<ProcessActivitySample> MeasureProcessActivity(TimeSpan duration, string excludedProcessName, CancellationToken cancel) => [];

    /// <summary>Read-only whole-system battery discharge samples; empty for captures that cannot measure battery power.</summary>
    IReadOnlyList<BatteryPowerSample> MeasureBattery(TimeSpan duration, CancellationToken cancel) => [];
}

internal sealed class WindowsBenchmarkCapture : IBenchmarkCaptureSystem
{
    public static readonly WindowsBenchmarkCapture Instance = new();
    private WindowsBenchmarkCapture() { }

    public string Record(ProcessStartInfo info, TimeSpan timeout, string csv)
    {
        using var process = Process.Start(info) ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.7b28a07c187d79ff"));
        var output = process.StandardOutput.ReadToEndAsync();
        var error = process.StandardError.ReadToEndAsync();
        if (!process.WaitForExit(timeout))
        {
            process.Kill();
            throw new TimeoutException(global::NovaisBoost.Core.Strings.T("legacy.421550717afb9338"));
        }
        return File.Exists(csv) ? "" : error.Result + output.Result;
    }

    public LatencySample MeasureLatency(TimeSpan duration, CancellationToken cancel) => LatencyProbe.Measure(duration, cancel);

    public IReadOnlyList<NetworkProbeSample> MeasureNetwork(TimeSpan duration, CancellationToken cancel) => NetworkTools.PingTrace("1.1.1.1", duration, cancel);

    public IReadOnlyList<ProcessActivitySample> MeasureProcessActivity(TimeSpan duration, string excludedProcessName, CancellationToken cancel) =>
        ProcessActivitySampler.Measure(duration, excludedProcessName, cancel);

    public IReadOnlyList<BatteryPowerSample> MeasureBattery(TimeSpan duration, CancellationToken cancel)
    {
        var reader = new WindowsBatteryTelemetryReader();
        if (!reader.Start())
            return [];
        var readings = new List<BatteryPowerSample>();
        try
        {
            var started = Stopwatch.GetTimestamp();
            while (!cancel.IsCancellationRequested && Stopwatch.GetElapsedTime(started) < duration)
            {
                readings.Add(new(Stopwatch.GetElapsedTime(started).TotalSeconds, reader.Read()));
                if (cancel.WaitHandle.WaitOne(TimeSpan.FromSeconds(1)))
                    break;
            }
            return readings;
        }
        finally { reader.Stop(); }
    }
}

/// <summary>Frame time capture through Intel PresentMon (2.x command line) plus a parallel DPC/ISR load sample.</summary>
internal static class Benchmark
{
    /// <summary>
    /// The PresentMon bundled next to the exe (tools\, verified against the pinned SHA256), or one the administrator put
    /// in the data folder. The PATH and the exe folder itself are not searched: PresentMon runs elevated.
    /// </summary>
    public static string? FindPresentMon(string dataDirectory, IActionLog log)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "tools", PresentMonTool.FileName);
        if (File.Exists(bundled))
        {
            using var stream = File.OpenRead(bundled);
            var hash = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(stream));
            if (hash == PresentMonTool.Sha256)
                return bundled;
            log.Warning($"PresentMon embutido ignorado: SHA256 {hash} diferente do esperado.");
        }
        var folder = Path.Combine(dataDirectory, "tools");
        return Directory.Exists(folder)
            ? Directory.EnumerateFiles(folder, "PresentMon*.exe").OrderByDescending(file => file, StringComparer.OrdinalIgnoreCase).FirstOrDefault()
            : null;
    }

    /// <param name="warmupSeconds">Seconds discarded at the start (0 for a single capture, 10 in an A/B session).</param>
    public static BenchmarkRun Capture(string presentMon, string processName, string game, string label, int seconds, AppServices app,
        double warmupSeconds = 0)
    {
        var folder = Path.Combine(app.DataDirectory, "benchmarks");
        Directory.CreateDirectory(folder);
        var stamp = DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var csv = Path.Combine(folder, $"{stamp}-{label}.csv");

        using var cancel = new CancellationTokenSource();
        var system = app.BenchmarkCapture;
        var token = cancel.Token;
        var latency = Task.Run(() => system.MeasureLatency(TimeSpan.FromSeconds(Math.Min(seconds, 30)), token));
        var network = Task.Run(() => system.MeasureNetwork(TimeSpan.FromSeconds(seconds), token));
        var processActivity = Task.Run(() => system.MeasureProcessActivity(TimeSpan.FromSeconds(seconds), processName, token));
        using var energyCancel = new CancellationTokenSource();
        var batteryPower = Task.Run(() => system.MeasureBattery(TimeSpan.FromSeconds(seconds), energyCancel.Token));
        var info = new ProcessStartInfo(presentMon)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (var argument in PresentMonTool.Arguments(processName, csv, seconds))
            info.ArgumentList.Add(argument);

        try
        {
            var detail = system.Record(info, TimeSpan.FromSeconds(seconds + 30), csv);
            if (!File.Exists(csv))
                throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.dca436d9bf89b834", ((object?)(processName) ?? string.Empty), ((object?)(detail) ?? string.Empty)).Trim());

            IReadOnlyList<FrameSample> frames;
            using (var reader = new StreamReader(csv))
                frames = FrameAnalysis.SkipWarmup(FrameAnalysis.ReadPresentMonFrames(reader), warmupSeconds);
            var stats = FrameAnalysis.Compute(frames, app.Settings.BenchmarkOrDefault.StutterMinimumMs);
            energyCancel.Cancel();
            IReadOnlyList<BatteryPowerSample> batteryReadings = [];
            try { batteryReadings = batteryPower.Wait(TimeSpan.FromSeconds(5)) ? batteryPower.Result : []; }
            catch (AggregateException) { }
            LatencySample? sample = null;
            try
            {
                sample = latency.Wait(TimeSpan.FromSeconds(10)) ? latency.Result : null;
            }
            catch (AggregateException)
            {
                // Latency is a bonus; frame data is the result.
            }

            NetworkDuringCapture? duringCapture = null;
            try
            {
                duringCapture = network.Wait(TimeSpan.FromSeconds(10)) ? CaptureNetwork.Summarize(network.Result, frames, stats.StutterBreakdown?.ThresholdMs ??
                    FrameAnalysis.DefaultStutterMinimumMs, warmupSeconds) : null;
            }
            catch (AggregateException)
            {
                // The network probe is a bonus; frame data is the result.
            }

            IReadOnlyList<ProcessActivitySample> activity = [];
            try
            {
                activity = processActivity.Wait(TimeSpan.FromSeconds(10)) ? processActivity.Result : [];
            }
            catch (AggregateException)
            {
                // Process polling is a bonus; frame data is the result.
            }

            var timestamp = DateTimeOffset.Now;
            var insights = FrameInsightAnalysis.Compute(frames);
            var attributions = FrameAttribution.Match(frames, activity,
                stats.StutterBreakdown?.ThresholdMs ?? FrameAnalysis.DefaultStutterMinimumMs, warmupSeconds);
            var run = new BenchmarkRun(label, game, timestamp, stats, sample,
                FrameAnalysis.Downsample(frames.Select(frame => frame.FrameTimeMs).ToArray(), 600),
                [.. ExistingMetrics.Frames(stats, frames, timestamp, insights),
                    ExistingMetrics.EnergyEfficiency(stats.AverageFps, batteryReadings, warmupSeconds, timestamp),
                    ExistingMetrics.Number("SY-25", timestamp, sample?.TimerResolutionMs, "ntdll NtQueryTimerResolution during capture"),
                    .. duringCapture is null ? [] : ExistingMetrics.CaptureNetwork(duringCapture, timestamp),
                    .. ExistingMetrics.CaptureAttributions(attributions, timestamp)],
                insights, duringCapture, attributions);
            File.WriteAllText(Path.Combine(folder, $"{stamp}-{label}.json"), JsonSerializer.Serialize(run, ReportStore.Json));
            app.Log.Info($"Benchmark {label} de {game}: {stats.AverageFps:0} FPS, {BenchmarkSession.Name(BenchmarkMetric.OnePercentLowFps)} {stats.OnePercentLowFps:0}.");
            return run;
        }
        finally
        {
            cancel.Cancel();
            energyCancel.Cancel();
        }
    }

    public static IReadOnlyList<BenchmarkRun> History(string dataDirectory)
    {
        var folder = Path.Combine(dataDirectory, "benchmarks");
        if (!Directory.Exists(folder))
            return [];
        return Directory.EnumerateFiles(folder, "*.json").Select(file =>
            {
                try
                {
                    return JsonSerializer.Deserialize<BenchmarkRun>(File.ReadAllText(file), ReportStore.Json);
                }
                catch (JsonException)
                {
                    return null;
                }
            })
            .OfType<BenchmarkRun>().OrderBy(run => run.CapturedAt).ToArray();
    }
}
