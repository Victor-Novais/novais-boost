using System.Diagnostics;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IViewTools
{
    bool NvidiaProfilesAvailable { get; }
    bool AmdProfilesAvailable(AppServices app);
    IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> GamePresets(IReadOnlyList<InstalledGame> games);
    double UploadMbps();
    IReadOnlyList<(string Name, long Memory)> Processes();
    void CloseProcesses(string name, IActionLog log);
    IReadOnlyList<StartupEntry> StartupEntries();
    IReadOnlyList<CleanupResult> Clean(IReadOnlyList<CleanupTarget> targets, bool dryRun, IActionLog log);
    IReadOnlyList<double> MouseTimestamps(TimeSpan duration);
    IReadOnlyList<UsbPollingResult> UsbPolling();
    QuickBenchResult QuickBench(string temporaryFolder);
    KernelLatencyReport KernelLatency(TimeSpan duration, IActionLog log, CpuModelMatch? model, CpuTopology? topology,
        IReadOnlyList<GameDefinition> games);
    LatencySample Latency(TimeSpan duration);
    BenchmarkRun Capture(string tool, string exe, string game, string label, int seconds, AppServices app, double warmup = 0);
}

internal sealed class WindowsViewTools : IViewTools
{
    public static readonly WindowsViewTools Instance = new();
    private WindowsViewTools() { }

    public bool NvidiaProfilesAvailable => NvidiaDrs.IsAvailable;
    public bool AmdProfilesAvailable(AppServices app) => app.Amd.IsAvailable;
    public IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> GamePresets(IReadOnlyList<InstalledGame> games) =>
        GamePresetFiles.Find(games);
    public double UploadMbps() => GameNetwork.UploadMbps();

    public IReadOnlyList<(string Name, long Memory)> Processes()
    {
        var result = new List<(string, long)>();
        foreach (var process in Process.GetProcesses())
            using (process)
            {
                try { result.Add((process.ProcessName, process.WorkingSet64)); }
                catch (InvalidOperationException) { }
            }
        return result;
    }

    public void CloseProcesses(string name, IActionLog log)
    {
        foreach (var process in Process.GetProcessesByName(name))
            using (process)
                try { process.Kill(entireProcessTree: true); }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    log.Warning($"Não foi possível fechar {name}: {error.Message}");
                }
    }

    public IReadOnlyList<StartupEntry> StartupEntries() => StartupApps.List();
    public IReadOnlyList<CleanupResult> Clean(IReadOnlyList<CleanupTarget> targets, bool dryRun, IActionLog log) =>
        [.. Cleaner.Run(targets, dryRun, log), Cleaner.CleanRecycleBin(dryRun, log)];
    public IReadOnlyList<double> MouseTimestamps(TimeSpan duration) => MousePolling.Record(duration);
    public IReadOnlyList<UsbPollingResult> UsbPolling() => UsbPollingProbe.Read();
    public QuickBenchResult QuickBench(string temporaryFolder) => QuickBenchRunner.Run(temporaryFolder);
    public KernelLatencyReport KernelLatency(TimeSpan duration, IActionLog log, CpuModelMatch? model, CpuTopology? topology,
        IReadOnlyList<GameDefinition> games)
    {
        var placement = new GameThreadPlacementAccumulator(model, topology, games);
        var saturation = new GameThreadSaturationAccumulator(games);
        var accumulator = new KernelLatencyAccumulator(placement, saturation);
        new EtwKernelTrace(log).Record(duration, accumulator.Add);
        return accumulator.Build(duration);
    }
    public LatencySample Latency(TimeSpan duration) => LatencyProbe.Measure(duration);
    public BenchmarkRun Capture(string tool, string exe, string game, string label, int seconds, AppServices app, double warmup = 0) =>
        Benchmark.Capture(tool, exe, game, label, seconds, app, warmup);
}
