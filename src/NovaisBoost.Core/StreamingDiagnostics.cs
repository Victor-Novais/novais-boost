using System.Text.RegularExpressions;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

public sealed record ObsStreamStatus(DateTimeOffset Timestamp, bool Active, bool Reconnecting,
    double Congestion, double SkippedFrames, double TotalFrames);

public sealed record StreamingProcessInfo(int ProcessId, string ProcessName, PriorityLevel Priority);

public sealed record StreamingGpuProcessReading(int ProcessId, string ProcessName, string Adapter,
    double UtilizationPercent, PriorityLevel Priority);

public static partial class StreamingDiagnostics
{
    private const double EncoderSaturationPercent = 95;
    private const double StreamCongestionThreshold = 0.05;

    public static IReadOnlyList<Finding> Evaluate(IReadOnlyList<MetricSample> encoderSamples,
        IReadOnlyList<ObsStreamStatus> streamStatuses,
        IReadOnlyList<StreamingGpuProcessReading> gpuProcesses,
        IReadOnlyCollection<string> gameExecutables)
    {
        var findings = new List<Finding>();
        AddEncoderSaturation(encoderSamples, findings);
        AddStreamCongestion(streamStatuses, findings);
        AddSharedGpuPriority(gpuProcesses, gameExecutables, findings);
        return findings;
    }

    public static IReadOnlyList<StreamingGpuProcessReading> MapGpuProcesses(
        IReadOnlyList<(string Instance, double Value)> counters,
        IReadOnlyList<StreamingProcessInfo> processes,
        IReadOnlyCollection<string> gameExecutables)
    {
        var byId = processes.Where(process => process.ProcessId > 0 && !string.IsNullOrWhiteSpace(process.ProcessName))
            .GroupBy(process => process.ProcessId).ToDictionary(group => group.Key, group => group.First());
        var gameNames = gameExecutables.Select(ProcessName).Where(name => name.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var selected = byId.Values.Where(process => IsObs(process.ProcessName) || gameNames.Contains(ProcessName(process.ProcessName)))
            .ToDictionary(process => process.ProcessId);
        return counters.Select(item => (Match: GpuEngineInstance().Match(item.Instance), item.Value))
            .Where(item => item.Match.Success && double.IsFinite(item.Value) && item.Value > 0 && item.Value <= 100)
            .Select(item =>
            {
                var match = item.Match;
                return (ProcessId: int.TryParse(match.Groups["pid"].Value, out var id) ? id : 0,
                    Adapter: match.Groups["luid"].Value, item.Value);
            })
            .Where(item => item.ProcessId > 0 && selected.ContainsKey(item.ProcessId))
            .GroupBy(item => (item.ProcessId, item.Adapter))
            .Select(group =>
            {
                var process = selected[group.Key.ProcessId];
                return new StreamingGpuProcessReading(process.ProcessId, process.ProcessName, group.Key.Adapter,
                    Math.Min(100, group.Sum(item => item.Value)), process.Priority);
            })
            .ToArray();
    }

    private static void AddEncoderSaturation(IReadOnlyList<MetricSample> samples, List<Finding> findings)
    {
        var saturated = samples.Where(sample => sample.MetricId == "ST-01" &&
                !string.IsNullOrWhiteSpace(sample.Dimension))
            .GroupBy(sample => sample.Dimension!, StringComparer.OrdinalIgnoreCase)
            .Any(group =>
            {
                var recent = group.OrderByDescending(sample => sample.Timestamp).Take(3).ToArray();
                return recent.Length == 3 && recent[0].Timestamp - recent[2].Timestamp <= TimeSpan.FromSeconds(4) &&
                    recent.Select((sample, index) => index == 0 || sample.Timestamp < recent[index - 1].Timestamp).All(value => value) &&
                    recent.All(sample => sample.Quality == MetricQuality.Measured && sample.Value is { } value &&
                        double.IsFinite(value) && value is >= EncoderSaturationPercent and <= 100);
            });
        if (saturated)
            findings.Add(new Finding("encoder-saturated", Severity.Warning,
                Strings.T("streaming.encoderSaturated.title"), Strings.T("streaming.encoderSaturated.detail"),
                Strings.T("streaming.encoderSaturated.advice"), "ST-01 NVML encoder utilization / PDH GPU Engine VideoEncode"));
    }

    private static void AddStreamCongestion(IReadOnlyList<ObsStreamStatus> statuses, List<Finding> findings)
    {
        var recent = statuses.Where(status => status.Active && !status.Reconnecting &&
                double.IsFinite(status.Congestion) && status.Congestion is >= 0 and <= 1 &&
                double.IsFinite(status.SkippedFrames) && status.SkippedFrames >= 0)
            .OrderBy(status => status.Timestamp).TakeLast(2).ToArray();
        if (recent.Length != 2 || recent[1].Timestamp <= recent[0].Timestamp ||
            recent[1].Timestamp - recent[0].Timestamp > TimeSpan.FromSeconds(4) ||
            recent[1].SkippedFrames <= recent[0].SkippedFrames || recent[1].Congestion < StreamCongestionThreshold)
            return;
        findings.Add(new Finding("stream-output-congestion", Severity.Warning,
            Strings.T("streaming.outputCongestion.title"),
            Strings.T("streaming.outputCongestion.detail", recent[1].SkippedFrames - recent[0].SkippedFrames,
                recent[1].Congestion),
            Strings.T("streaming.outputCongestion.advice"), "OBS obs-websocket v5 GetStreamStatus outputCongestion/outputSkippedFrames"));
    }

    private static void AddSharedGpuPriority(IReadOnlyList<StreamingGpuProcessReading> processes,
        IReadOnlyCollection<string> gameExecutables, List<Finding> findings)
    {
        var games = gameExecutables.Select(ProcessName).Where(name => name.Length > 0)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
        var obs = processes.Where(process => IsObs(process.ProcessName) && IsValidGpuReading(process)).ToArray();
        var game = processes.Where(process => games.Contains(ProcessName(process.ProcessName)) &&
            process.Priority <= PriorityLevel.Normal && IsValidGpuReading(process)).ToArray();
        var match = (from obsProcess in obs
            from gameProcess in game
            where string.Equals(obsProcess.Adapter, gameProcess.Adapter, StringComparison.OrdinalIgnoreCase)
            select (obsProcess, gameProcess)).FirstOrDefault();
        if (match.obsProcess is null)
            return;
        var priority = match.gameProcess.Priority switch
        {
            PriorityLevel.Idle => Strings.T("streaming.priority.idle"),
            PriorityLevel.BelowNormal => Strings.T("streaming.priority.belowNormal"),
            _ => Strings.T("streaming.priority.normal")
        };
        findings.Add(new Finding("stream-shared-gpu-priority", Severity.Info,
            Strings.T("streaming.sharedGpu.title"),
            Strings.T("streaming.sharedGpu.detail", match.gameProcess.ProcessName, match.gameProcess.Adapter,
                priority), Strings.T("streaming.sharedGpu.advice"),
            "PDH GPU Engine instance PID/LUID + read-only Process.PriorityClass"));
    }

    private static bool IsValidGpuReading(StreamingGpuProcessReading reading) =>
        !string.IsNullOrWhiteSpace(reading.Adapter) && double.IsFinite(reading.UtilizationPercent) &&
        reading.UtilizationPercent > 0 && reading.UtilizationPercent <= 100;

    private static bool IsObs(string name) => ProcessName(name).Equals("obs64", StringComparison.OrdinalIgnoreCase);

    private static string ProcessName(string name) => Path.GetFileNameWithoutExtension(name.Trim());

    [GeneratedRegex(@"pid_(?<pid>\d+)_luid_(?<luid>0x[0-9a-fA-F]+_0x[0-9a-fA-F]+)_phys_\d+_eng_\d+_engtype_.+$", RegexOptions.IgnoreCase)]
    private static partial Regex GpuEngineInstance();
}
