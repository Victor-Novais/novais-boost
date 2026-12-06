using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Testing;
using System.Text.Json;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ObsCaptureCostViewTests
{
    private static BenchmarkRun Run(double fps) => new("fixture", "fixture", DateTimeOffset.UnixEpoch,
        new FrameStats(1000, 10, fps, fps * 0.7, fps * 0.6, 1000 / fps, 11, 0), null);

    [Fact]
    public void CapturePairsAlternateWhichConditionComesFirst()
    {
        var order = new List<(ObsCaptureCondition, int)>();

        var runs = ObsCaptureCostView.CapturePairs(3, (condition, round) =>
        {
            order.Add((condition, round));
            return Run(condition == ObsCaptureCondition.Recording ? 195 : 200);
        });

        Assert.NotNull(runs);
        Assert.Equal([
            (ObsCaptureCondition.Stopped, 1), (ObsCaptureCondition.Recording, 1),
            (ObsCaptureCondition.Recording, 2), (ObsCaptureCondition.Stopped, 2),
            (ObsCaptureCondition.Stopped, 3), (ObsCaptureCondition.Recording, 3)
        ], order);
        Assert.Equal(3, runs.Value.Stopped.Count);
        Assert.Equal(3, runs.Value.Recording.Count);
    }

    [Fact]
    public void CancellationStopsWithoutGeneratingPartialComparison()
    {
        var calls = 0;

        var runs = ObsCaptureCostView.CapturePairs(3, (_, _) =>
        {
            calls++;
            return calls == 2 ? null : Run(200);
        });

        Assert.Null(runs);
        Assert.Equal(2, calls);
    }

    [Fact]
    public void RoundCountMatchesTheSharedBenchmarkLimits()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => ObsCaptureCostView.CapturePairs(2, (_, _) => Run(200)));
        Assert.Throws<ArgumentOutOfRangeException>(() => ObsCaptureCostView.CapturePairs(6, (_, _) => Run(200)));
    }

    [Fact]
    public void RunCapturesAlternatingLocalConditionsAndSavesMeasuredReport()
    {
        using var fixture = new MenuFixture();
        var tools = new CaptureTools();
        var app = CreateApp(fixture, tools);

        var output = ConsoleReviewTests.Draw(_ => Assert.Equal(0, ObsCaptureCostView.Run(app, "presentmon.exe", "cs2", 3)),
            app, "s\ns\ns\ns\ns\ns\n");

        Assert.Equal(6, tools.Captures.Count);
        Assert.Equal(["stopped", "recording", "recording", "stopped", "stopped", "recording"],
            tools.Captures.Select(call => call.Label.Split('-')[2]));
        Assert.All(tools.Captures, call =>
        {
            Assert.Equal("presentmon.exe", call.Tool);
            Assert.Equal("cs2.exe", call.Executable);
            Assert.Equal("Counter-Strike 2", call.Game);
            Assert.Equal(ObsCaptureCostView.CaptureSeconds, call.Seconds);
            Assert.Equal(BenchmarkSession.WarmupSeconds, call.Warmup);
        });
        Assert.Contains(Strings.T("obsCost.title", "Counter-Strike 2"), output);
        Assert.Contains(Strings.T("obsCost.resultsTitle", "Counter-Strike 2"), output);
        var reportPath = Assert.Single(Directory.GetFiles(Path.Combine(fixture.Directory, "reports"), "obs-cost-*.json"));
        Assert.Contains(reportPath, output);
        var report = Assert.IsType<ObsCaptureCostReport>(JsonSerializer.Deserialize<ObsCaptureCostReport>(
            File.ReadAllText(reportPath), ReportStore.Json));
        Assert.Equal(3, report.Rounds);
        Assert.Equal(40, report.CaptureSeconds);
        Assert.Equal(MetricQuality.Measured, report.CostMetric.Quality);
        Assert.Equal("ST-03", report.CostMetric.MetricId);
    }

    [Fact]
    public void RunReportsCancellationAndCaptureFailureWithoutSavingPartialResults()
    {
        using var fixture = new MenuFixture();
        var tools = new CaptureTools();
        var app = CreateApp(fixture, tools);

        var cancelled = ConsoleReviewTests.Draw(_ => Assert.Equal(1, ObsCaptureCostView.Run(app, "presentmon.exe", "cs2", 3)),
            app, "n\n");
        Assert.Contains(Strings.T("obsCost.cancelled"), cancelled);
        Assert.Empty(tools.Captures);

        tools.FailAtCapture = 1;
        var failed = ConsoleReviewTests.Draw(_ => Assert.Equal(1, ObsCaptureCostView.Run(app, "presentmon.exe", "cs2", 3)),
            app, "s\n");
        Assert.Contains(Strings.T("obsCost.captureFailed", nameof(IOException)), failed);
        Assert.Contains(fixture.Messages, message => message.Contains("OBS A/B round 1", StringComparison.Ordinal));
        Assert.False(Directory.Exists(Path.Combine(fixture.Directory, "reports")));
    }

    [Fact]
    public void RunRejectsUnknownGamesAndRoundsOutsideTheSharedLimits()
    {
        using var fixture = new MenuFixture();
        var tools = new CaptureTools();
        var app = CreateApp(fixture, tools);

        var missingGame = ConsoleReviewTests.Draw(_ => Assert.Equal(2, ObsCaptureCostView.Run(app, "presentmon.exe", "obs", 3)), app, string.Empty);
        Assert.Contains(Strings.T("obsCost.gameMissing", "obs"), missingGame);

        var badRounds = ConsoleReviewTests.Draw(_ => Assert.Equal(2, ObsCaptureCostView.Run(app, "presentmon.exe", "cs2", 2)), app, string.Empty);
        Assert.Contains(Strings.T("obsCost.badRounds"), badRounds);
        Assert.Empty(tools.Captures);
    }

    private static AppServices CreateApp(MenuFixture fixture, CaptureTools tools)
    {
        var game = DataCatalog.Games().Single(item => item.Id == "cs2");
        return fixture.Create([], [new InstalledGame(game, Path.Combine(fixture.Directory, game.Executables[0]))], viewTools: tools);
    }

    private sealed class CaptureTools : IViewTools
    {
        public List<CaptureCall> Captures { get; } = [];
        public int FailAtCapture { get; set; }
        public bool NvidiaProfilesAvailable => false;
        public bool AmdProfilesAvailable(AppServices app) => false;
        public IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> GamePresets(IReadOnlyList<InstalledGame> games) => [];
        public double UploadMbps() => 0;
        public IReadOnlyList<(string Name, long Memory)> Processes() => [];
        public void CloseProcesses(string name, IActionLog log) { }
        public IReadOnlyList<StartupEntry> StartupEntries() => [];
        public IReadOnlyList<CleanupResult> Clean(IReadOnlyList<CleanupTarget> targets, bool dryRun, IActionLog log) => [];
        public IReadOnlyList<double> MouseTimestamps(TimeSpan duration) => [];
        public IReadOnlyList<UsbPollingResult> UsbPolling() => [];
        public QuickBenchResult QuickBench(string temporaryFolder) => throw new NotSupportedException();
        public KernelLatencyReport KernelLatency(TimeSpan duration, IActionLog log, CpuModelMatch? model, CpuTopology? topology,
            IReadOnlyList<GameDefinition> games) => throw new NotSupportedException();
        public LatencySample Latency(TimeSpan duration) => throw new NotSupportedException();
        public BenchmarkRun Capture(string tool, string exe, string game, string label, int seconds, AppServices app, double warmup = 0)
        {
            Captures.Add(new(tool, exe, game, label, seconds, warmup));
            if (FailAtCapture > 0 && Captures.Count == FailAtCapture)
                throw new IOException("fixture capture failure");
            var recording = label.Contains("recording", StringComparison.Ordinal);
            var fps = recording ? 190d : 200d;
            var low = recording ? 110d : 120d;
            var stats = new FrameStats(1000, 10, fps, low, low * 0.8, 1000 / fps, 11, 0);
            return new(label, game, DateTimeOffset.UnixEpoch, stats, null);
        }
    }

    private sealed record CaptureCall(string Tool, string Executable, string Game, string Label, int Seconds, double Warmup);
}
