using System.Buffers.Binary;
using System.Diagnostics;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class LivePresentMonTests
{
    private static readonly GameDefinition Game = new("fixture-game", "Fixture Game", ["game.exe"], "VAC", null, [], []);

    [Fact]
    public void SamplerReadsIncrementalFramesAndCleansItsCaptureWhenTheGameStops()
    {
        var clock = new StepClock();
        var processes = new MutableProcessSource([new(42, "game")]);
        var capture = new FakeCapture();
        var factory = new FakeCaptureFactory((_, arguments) =>
        {
            var path = OutputPath(arguments);
            File.WriteAllText(path, "MsBetweenPresents\n");
            return capture;
        });
        using var sampler = new PresentMonLiveFrameRateSampler("fixture-presentmon.exe", [Game], new RecordingLog(),
            clock, processes, factory);

        Assert.Equal(new("Fixture Game", null), sampler.Sample());
        Assert.Equal("game.exe", factory.Arguments[Array.IndexOf(factory.Arguments.ToArray(), "--process_name") + 1]);
        Assert.Contains("--terminate_on_proc_exit", factory.Arguments);
        Assert.DoesNotContain("--stop_existing_session", factory.Arguments);
        var csvPath = factory.CsvPath!;
        var captureDirectory = Path.GetDirectoryName(csvPath)!;

        File.AppendAllText(csvPath, "10\n20");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, sampler.Sample().FramesPerSecond);

        File.AppendAllText(csvPath, "\n30\n");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(2, sampler.Sample().FramesPerSecond);

        processes.Set([]);
        Assert.Equal(new(null, null), sampler.Sample());
        Assert.False(File.Exists(csvPath));
        Assert.False(Directory.Exists(captureDirectory));
        Assert.Equal(1, capture.Kills);
        Assert.Equal(1, capture.Waits);
        Assert.Equal(1, capture.Disposals);
    }

    [Fact]
    public void SamplerRestartsForANewProcessAndHandlesTruncatedCsvAndZeroElapsedTime()
    {
        var clock = new StepClock();
        var processes = new MutableProcessSource([new(90, "game"), new(42, "game")]);
        var captures = new List<FakeCapture>();
        var factory = new FakeCaptureFactory((_, arguments) =>
        {
            File.WriteAllText(OutputPath(arguments), "MsBetweenPresents\n");
            var capture = new FakeCapture();
            captures.Add(capture);
            return capture;
        });
        using var sampler = new PresentMonLiveFrameRateSampler("fixture-presentmon.exe", [Game], new RecordingLog(),
            clock, processes, factory);

        sampler.Sample();
        var csvPath = factory.CsvPath!;
        File.AppendAllText(csvPath, "10\n20\n30\n");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(3, sampler.Sample().FramesPerSecond);

        File.AppendAllText(csvPath, "40\n");
        Assert.Null(sampler.Sample().FramesPerSecond);
        File.WriteAllText(csvPath, "MsBetweenPresents\n16\n");
        clock.Advance(TimeSpan.FromSeconds(1));
        Assert.Equal(1, sampler.Sample().FramesPerSecond);

        processes.Set([new(43, "game")]);
        Assert.Equal(new("Fixture Game", null), sampler.Sample());
        Assert.Equal(2, factory.Starts);
        Assert.Equal(1, captures[0].Disposals);
        Assert.Equal(2, captures.Count);
    }

    [Fact]
    public void SamplerSkipsStreamingTargetsAndMissingPresentMonAndReturnsUnavailableOnProcessReadFailure()
    {
        var clock = new StepClock();
        var streaming = new GameDefinition("obs", "OBS", ["obs64.exe"], "nenhum", null, [], []);
        var processes = new MutableProcessSource([new(12, "obs64")]);
        var factory = new FakeCaptureFactory((_, _) => throw new Xunit.Sdk.XunitException("capture must not start"));
        using var noTool = new PresentMonLiveFrameRateSampler(null, [streaming, Game], new RecordingLog(), clock, processes, factory);
        Assert.Equal(new(null, null), noTool.Sample());
        Assert.Equal(0, factory.Starts);

        processes.Set([new(42, "game")]);
        Assert.Equal(new("Fixture Game", null), noTool.Sample());
        Assert.Equal(0, factory.Starts);

        processes.Failure = new InvalidOperationException("process snapshot unavailable");
        Assert.Equal(new(null, null), noTool.Sample());
    }

    [Fact]
    public void SamplerFailureIsLoggedAndDoesNotRetryUntilTheGameSessionChanges()
    {
        var processes = new MutableProcessSource([new(42, "game")]);
        var log = new RecordingLog();
        var factory = new FakeCaptureFactory((_, _) => throw new InvalidOperationException("fixture startup failure"));
        using var sampler = new PresentMonLiveFrameRateSampler("fixture-presentmon.exe", [Game], log, new StepClock(), processes, factory);

        Assert.Equal(new("Fixture Game", null), sampler.Sample());
        Assert.Equal(new("Fixture Game", null), sampler.Sample());
        Assert.Equal(1, factory.Starts);
        Assert.Contains(log.Warnings, warning => warning.Contains("InvalidOperationException", StringComparison.Ordinal));

        processes.Set([]);
        sampler.Sample();
        processes.Set([new(42, "game")]);
        sampler.Sample();
        Assert.Equal(2, factory.Starts);
    }

    [Fact]
    public void SamplerReportsAnExitedCaptureOnceAndDisposeIsIdempotent()
    {
        var processes = new MutableProcessSource([new(42, "game")]);
        var capture = new FakeCapture();
        var log = new RecordingLog();
        var factory = new FakeCaptureFactory((_, arguments) =>
        {
            File.WriteAllText(OutputPath(arguments), "MsBetweenPresents\n");
            return capture;
        });
        var sampler = new PresentMonLiveFrameRateSampler("fixture-presentmon.exe", [Game], log, new StepClock(), processes, factory);
        sampler.Sample();
        capture.Exited = true;

        Assert.Equal(new("Fixture Game", null), sampler.Sample());
        Assert.Single(log.Warnings);
        Assert.Equal(1, capture.Disposals);
        sampler.Dispose();
        sampler.Dispose();
        Assert.Throws<ObjectDisposedException>(() => sampler.Sample());
    }

    [WindowsFact]
    public void WindowsProcessSnapshotIncludesTheTestProcessAndNativeCaptureFactoryStartsAReadOnlyChild()
    {
        Assert.Contains(new WindowsLiveProcessSnapshotSource().Snapshot(), process => process.ProcessId == Environment.ProcessId);

        var executable = Environment.ProcessPath;
        Assert.False(string.IsNullOrWhiteSpace(executable));
        using var process = new WindowsLiveCaptureProcessFactory().Start(executable!, ["--version"]);
        Assert.NotNull(process);
        Assert.True(process!.WaitForExit(TimeSpan.FromSeconds(15)));
        Assert.True(process.HasExited);
    }

    private static string OutputPath(IReadOnlyList<string> arguments) => arguments[Array.IndexOf(arguments.ToArray(), "--output_file") + 1];

    private sealed class MutableProcessSource(IReadOnlyList<LiveProcessSnapshot> initial) : ILiveProcessSnapshotSource
    {
        private IReadOnlyList<LiveProcessSnapshot> _processes = initial;
        public Exception? Failure { get; set; }
        public IReadOnlyList<LiveProcessSnapshot> Snapshot() => Failure is null ? _processes : throw Failure;
        public void Set(IReadOnlyList<LiveProcessSnapshot> processes) => _processes = processes;
    }

    private sealed class FakeCaptureFactory(Func<string, IReadOnlyList<string>, ILiveCaptureProcess?> start) : ILiveCaptureProcessFactory
    {
        public int Starts { get; private set; }
        public string? CsvPath { get; private set; }
        public IReadOnlyList<string> Arguments { get; private set; } = [];

        public ILiveCaptureProcess? Start(string executable, IReadOnlyList<string> arguments)
        {
            Starts++;
            Arguments = arguments;
            CsvPath = OutputPath(arguments);
            return start(executable, arguments);
        }
    }

    private sealed class FakeCapture : ILiveCaptureProcess
    {
        public bool Exited { get; set; }
        public int Kills { get; private set; }
        public int Waits { get; private set; }
        public int Disposals { get; private set; }
        public bool HasExited => Exited;
        public void Kill() { Kills++; Exited = true; }
        public bool WaitForExit(TimeSpan timeout) { Waits++; return Exited; }
        public void Dispose() => Disposals++;
    }

    private sealed class StepClock : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(_ticks);
        public void Advance(TimeSpan duration) => _ticks += duration.Ticks;
    }

    private sealed class RecordingLog : IActionLog
    {
        public List<string> Warnings { get; } = [];
        public void Info(string message) { }
        public void Warning(string message) => Warnings.Add(message);
        public void Error(string message) { }
    }
}
