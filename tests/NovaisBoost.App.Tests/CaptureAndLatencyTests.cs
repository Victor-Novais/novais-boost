using System.Diagnostics;
using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class CaptureAndLatencyTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CapturePassesArgumentsExactlyAndSavesFramesEvenWhenLatencyFails(bool failLatency)
    {
        using var fixture = new MenuFixture();
        var recorder = new CaptureDouble { FailLatency = failLatency };
        var app = fixture.Create([], configure: runtime => runtime with { BenchmarkCapture = recorder });
        new AppSettings(Benchmark: new BenchmarkSettings(4)).Save(fixture.Directory);
        var run = Benchmark.Capture("fixture-tool.exe", "game with space.exe", "Jogo de teste", "antes", 60, app, 0.5);

        Assert.Equal(20, run.Stats.Frames);
        Assert.Equal(1, run.Stats.Stutters);
        Assert.Equal(8, run.Stats.StutterBreakdown!.ThresholdMs);
        Assert.Equal(!failLatency, run.Latency is not null);
        Assert.Equal(TimeSpan.FromSeconds(30), recorder.LatencyDuration);
        Assert.Equal(TimeSpan.FromSeconds(90), recorder.Deadline);
        Assert.Contains("game with space.exe", recorder.Arguments);
        Assert.Contains("--terminate_after_timed", recorder.Arguments);
        Assert.Contains("--no_console_stats", recorder.Arguments);
        Assert.Equal("antes", Assert.Single(Benchmark.History(fixture.Directory)).Label);
        Assert.Single(Directory.GetFiles(Path.Combine(fixture.Directory, "benchmarks"), "*.csv"));
        Assert.Null(run.Telemetry!.Single(sample => sample.MetricId == "EN-01").Value);
    }

    [Fact]
    public void CaptureReportsFpsPerWattOnlyFromBatteryDischargeSamples()
    {
        using var fixture = new MenuFixture();
        var readings = new BatteryPowerSample[]
        {
            new(10, new(PowerSource.Battery, 70, 40, 90, "fixture")),
            new(20, new(PowerSource.Battery, 69, 50, 89, "fixture"))
        };
        var app = fixture.Create([], configure: runtime => runtime with
        {
            BenchmarkCapture = new CaptureDouble { BatteryReadings = readings }
        });

        var run = Benchmark.Capture("fixture-tool.exe", "game.exe", "Jogo", "antes", 60, app);

        var sample = run.Telemetry!.Single(item => item.MetricId == "EN-01");
        Assert.Equal(EnergyEfficiencyAnalysis.FpsPerWatt(run.Stats.AverageFps, readings), sample.Value);
        Assert.Equal(MetricQuality.Measured, sample.Quality);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void CaptureFailureHasContextAndLeavesNoIncompleteBenchmarkHistory(bool timeout)
    {
        using var fixture = new MenuFixture();
        var recorder = new CaptureDouble { NoCsv = true, TimedOut = timeout };
        var app = fixture.Create([], configure: runtime => runtime with { BenchmarkCapture = recorder });
        if (timeout)
            Assert.Throws<TimeoutException>(() => Benchmark.Capture("fixture-tool.exe", "fixture.exe", "Jogo", "antes", 20, app));
        else
        {
            var failure = Assert.Throws<InvalidOperationException>(() => Benchmark.Capture("fixture-tool.exe", "fixture.exe", "Jogo", "antes", 20, app));
            Assert.Contains("fixture.exe", failure.Message);
            Assert.Contains("replay had no frames", failure.Message);
        }
        Assert.Empty(Benchmark.History(fixture.Directory));
    }

    [Fact]
    public void PingTraceKeepsLostProbesAndStopsWhenTheDurationEnds()
    {
        var clock = new StepClock();
        var answers = new Queue<double?>([12, null, 15, 14]);
        var samples = NetworkTools.PingTrace(TimeSpan.FromSeconds(2), () =>
        {
            clock.Advance(TimeSpan.FromMilliseconds(500));
            return answers.Dequeue();
        }, TimeSpan.Zero, clock, CancellationToken.None);
        Assert.Equal([12d, null, 15d, 14d], samples.Select(sample => sample.RttMs));
        Assert.Equal([0d, 0.5, 1, 1.5], samples.Select(sample => sample.OffsetSeconds));

        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();
        Assert.Empty(NetworkTools.PingTrace(TimeSpan.FromSeconds(5), () => 1, TimeSpan.Zero, clock, cancelled.Token));
    }

    private sealed class StepClock : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public void Advance(TimeSpan step) => _ticks += step.Ticks;
    }

    [Fact]
    public void LatencySummarizesAllReadingsAfterTheQueryWarmup()
    {
        var stats = LatencyProbe.Summarize([(1, 2, 3, 4), (2, 4, 6, 8)], () => 5_000);
        Assert.Equal(new LatencySample(1.5, 2, 3, 4, 4.5, 6, 0.5), stats);
        Assert.Equal(5, LatencyProbe.Summarize([(5, 0, 0, 0)], () => 0).DpcPeakPercent);
        Assert.Throws<InvalidOperationException>(() => LatencyProbe.Summarize([], () => throw new InvalidDataException()));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BufferbloatMeasuresLoadedLatencyAndHandlesAStoppedDownload(bool fails)
    {
        using var ready = new ManualResetEventSlim();
        var idle = NetworkAnalysis.Ping([10, 12, null]);
        var loaded = NetworkAnalysis.Ping([70, 71, 72]);
        var result = NetworkTools.Bufferbloat(() => idle, () => loaded, async (count, token) =>
        {
            try
            {
                if (fails)
                    throw new IOException("simulated connection loss");
                using var stream = new MemoryStream(new byte[150_000]);
                await NetworkTools.ReadLoad(stream, count, token);
                ready.Set();
                await Task.Delay(Timeout.InfiniteTimeSpan, token);
            }
            finally { ready.Set(); }
        }, token => Assert.True(ready.Wait(TimeSpan.FromSeconds(5), token)), TimeSpan.FromSeconds(5));

        Assert.Equal(idle, result.Idle);
        Assert.Equal(loaded, result.Loaded);
        if (fails)
            Assert.Equal(0, result.DownloadMbps);
        else
            Assert.True(result.DownloadMbps > 0);
    }

    [Fact]
    public void GameNetworkRanksOnlyValidRecordedRelaysAndCountsTcpFailures()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", "valve-relays.json"));
        var ranked = GameNetwork.RankRelays(json, address => NetworkAnalysis.Ping(address == "192.0.2.15" ? [10, 11] : [30, 31]));
        Assert.Equal(["Sao Paulo (gru)", "Miami (mia)"], ranked.Select(row => row.Name));

        var samples = new Queue<Func<double?>>([() => 12, () => null, () => throw new AggregateException(new IOException())]);
        var waits = 0;
        var ping = GameNetwork.SampleTcp(3, () => samples.Dequeue()(), () => waits++);
        Assert.Equal((3, 1, 12d), (ping.Sent, ping.Received, ping.AverageMs));
        Assert.Equal(3, waits);
    }

    private sealed class CaptureDouble : IBenchmarkCaptureSystem
    {
        public bool FailLatency { get; init; }
        public bool NoCsv { get; init; }
        public bool TimedOut { get; init; }
        public IReadOnlyList<BatteryPowerSample> BatteryReadings { get; init; } = [];
        public string[] Arguments { get; private set; } = [];
        public TimeSpan Deadline { get; private set; }
        public TimeSpan LatencyDuration { get; private set; }

        public string Record(ProcessStartInfo info, TimeSpan timeout, string csv)
        {
            Arguments = info.ArgumentList.ToArray();
            Deadline = timeout;
            if (TimedOut)
                throw new TimeoutException("replay timeout");
            if (NoCsv)
                return "replay had no frames";
            Assert.Equal(csv, Arguments[Array.IndexOf(Arguments, "--output_file") + 1]);
            File.WriteAllLines(csv, ["FrameTime", "600", .. Enumerable.Repeat("4", 19), "10"]);
            return "";
        }
        public LatencySample MeasureLatency(TimeSpan duration, CancellationToken cancel)
        {
            LatencyDuration = duration;
            if (FailLatency)
                throw new InvalidOperationException("fixture has no latency counters");
            return new LatencySample(1, 2, 3, 4, 5, 6, 0.5);
        }

        public IReadOnlyList<BatteryPowerSample> MeasureBattery(TimeSpan duration, CancellationToken cancel) => BatteryReadings;
    }
}
