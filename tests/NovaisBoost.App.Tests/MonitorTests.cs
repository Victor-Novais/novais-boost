using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class MonitorTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public MonitorTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    [Theory]
    [InlineData(new[] { "--monitor" }, null, null, null)]
    [InlineData(new[] { "--monitor", "--segundos", "600", "--csv", "out.csv" }, 600, "out.csv", null)]
    [InlineData(new[] { "--monitor", "--segundos", "0" }, null, null, "monitor.badDuration")]
    [InlineData(new[] { "--monitor", "--segundos", "-5" }, null, null, "monitor.badDuration")]
    [InlineData(new[] { "--monitor", "--segundos" }, null, null, "monitor.badDuration")]
    [InlineData(new[] { "--monitor", "--csv" }, null, null, "monitor.badCsv")]
    [InlineData(new[] { "--monitor", "--csv", "--segundos" }, null, null, "monitor.badCsv")]
    public void OptionsAcceptDurationAndCsvAndRejectMalformedValues(string[] args, int? seconds, string? csv, string? error)
    {
        var options = MonitorOptions.Parse(args);
        Assert.Equal(seconds is null ? null : TimeSpan.FromSeconds(seconds.Value), options.Duration);
        Assert.Equal(csv, options.CsvPath);
        Assert.Equal(error, options.ErrorKey);
        Assert.Equal(ReadOnlyMode.Monitor, ReadOnlyCommand.Parse(args).Mode);
    }

    [Fact]
    public void ObsConnectionRequiresExplicitMonitorOptIn()
    {
        Assert.False(MonitorOptions.Parse(["--monitor"]).ObsWebSocketEnabled);
        Assert.True(MonitorOptions.Parse(["--monitor", "--obs"]).ObsWebSocketEnabled);
    }

    [Fact]
    public void MonitorDisplaysStreamingRuleFindingsAndEmptyState()
    {
        var terminal = new TestConsole();
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var start = DateTimeOffset.UnixEpoch;
            var samples = Enumerable.Range(0, 3).Select(second => new MetricSample("ST-01", start.AddSeconds(second),
                97, "fixture encoder", MetricQuality.Measured, "adapter")).ToArray();
            var findings = StreamingDiagnostics.Evaluate(samples, [], [], ["game.exe"]);
            MonitorView.DrawStreamingFindings(findings);
            Assert.Contains(Strings.T("streaming.encoderSaturated.title"), terminal.Output);

            var emptyTerminal = new TestConsole();
            AnsiConsole.Console = emptyTerminal;
            MonitorView.DrawStreamingFindings([]);
            Assert.Contains(Strings.T("monitor.noStreamingFindings"), emptyTerminal.Output);
        }
        finally { AnsiConsole.Console = previous; }
    }

    [Fact]
    public void OptInMonitorEvaluatesEncoderStreamAndSharedGpuRulesWithFakes()
    {
        var terminal = new TestConsole().Width(180);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var clock = new StepClock();
            var encoder = new FixtureEncoderSource();
            var obs = new FixtureObsStatusSource();
            var gpuReader = new FixtureStreamingGpuReader();
            var gameExecutable = DataCatalog.Games().Single(game => game.Id == "cs2").Executables[0];
            var exit = MonitorView.Run(new(TimeSpan.FromSeconds(3), null, null, ObsWebSocketEnabled: true),
                MetricCatalog.LoadEmbedded(), [encoder, obs], new NullLog(), clock, () => false, clock.Advance,
                live: false, batteryReader: new FixtureBatteryReader(new(PowerSource.Unknown, null, null, null, "fixture")),
                frameRateSampler: new FixtureFrameRateSampler(new(null, null)), streamingGpuProcessReaderFactory: () => gpuReader);

            Assert.Equal(0, exit);
            Assert.Contains(Strings.T("streaming.encoderSaturated.title"), terminal.Output);
            Assert.Contains(Strings.T("streaming.outputCongestion.title"), terminal.Output);
            Assert.Contains(Strings.T("streaming.sharedGpu.title"), terminal.Output);
            Assert.Equal(3, gpuReader.ReadCalls);
            Assert.Equal(1, gpuReader.Disposed);
        }
        finally { AnsiConsole.Console = previous; }
    }

    [Fact]
    public void MonitorRunsForTheDurationWritesEveryReadingAndShowsTheTable()
    {
        var directory = Directory.CreateTempSubdirectory();
        var terminal = new TestConsole().Width(180);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var clock = new StepClock();
            var csv = Path.Combine(directory.FullName, "logs", "monitor.csv");
            var memory = new MemorySource(() => new MemoryUsage(32L << 30, 8L << 30, 0), () => new MemoryStats(1L << 30, 2L << 30));
            var nvml = new NvmlSource(() => new Dictionary<string, GpuSensors> { ["RTX"] = new(60, 95, GpuSensors.SwPowerCap, 4L << 30) });
            var exit = MonitorView.Run(new(TimeSpan.FromSeconds(5), csv, null), MetricCatalog.LoadEmbedded(), [memory, nvml],
                new NullLog(), clock, () => false, clock.Advance, live: false);

            Assert.Equal(0, exit);
            var lines = File.ReadAllLines(csv);
            Assert.Equal(TelemetrySession.CsvHeader, lines[0]);
            Assert.Equal(5 * (MemorySource.Description.MetricIds.Count + NvmlSource.Description.MetricIds.Count + 1), lines.Length - 1);
            Assert.Contains(lines, line => line.StartsWith("GP-01,", StringComparison.Ordinal) && line.EndsWith("\"RTX\"", StringComparison.Ordinal));
            Assert.Contains(Strings.T("metrics.area.gpu"), terminal.Output);
            Assert.Contains("75,0%", terminal.Output);
            Assert.Contains(Strings.T("monitor.yes"), terminal.Output);
            Assert.Contains("memory: Active", terminal.Output);
        }
        finally
        {
            AnsiConsole.Console = previous;
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void MonitorShowsBatteryTelemetryAndWritesAuxiliaryRows()
    {
        var directory = Directory.CreateTempSubdirectory();
        var terminal = new TestConsole().Width(180);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var clock = new StepClock();
            var csv = Path.Combine(directory.FullName, "monitor.csv");
            var battery = new FixtureBatteryReader(new BatteryTelemetryReading(PowerSource.Battery, 72, 38.5, 94, "fixture")
            {
                BatteryStatus = 6,
                WearPercent = 12.5,
                CycleCount = 321
            });
            var memory = new MemorySource(() => new MemoryUsage(16L << 30, 4L << 30, 0), () => new MemoryStats(1, 2));
            var frameRate = new FixtureFrameRateSampler(new("Jogo conhecido", 125));

            var exit = MonitorView.Run(new(TimeSpan.FromSeconds(1), csv, null), MetricCatalog.LoadEmbedded(), [memory],
                new NullLog(), clock, () => false, clock.Advance, live: false, battery, frameRate);

            Assert.Equal(0, exit);
            var lines = File.ReadAllLines(csv);
            Assert.Contains(lines, line => line.StartsWith("battery.wear-percent,", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("battery.cycle-count,", StringComparison.Ordinal));
            Assert.Contains(lines, line => line.StartsWith("EN-01,", StringComparison.Ordinal) && line.Contains(",3.246753", StringComparison.Ordinal));
            Assert.Contains("Bateria em tempo real", terminal.Output);
            Assert.Contains("13%", terminal.Output);
            Assert.Contains(Strings.T(MetricCatalog.LoadEmbedded().Find("EN-01")!.Name), terminal.Output);
            Assert.Equal(1, battery.Stopped);
            Assert.Equal(1, frameRate.Disposed);
        }
        finally
        {
            AnsiConsole.Console = previous;
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void MonitorStopsOnKeyAndReportsWhenNoSourceIsAvailable()
    {
        var terminal = new TestConsole();
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var clock = new StepClock();
            var noGpu = new NvmlSource(() => new Dictionary<string, GpuSensors>());
            Assert.Equal(1, MonitorView.Run(new(null, null, null), MetricCatalog.LoadEmbedded(), [noGpu], new NullLog(), clock,
                () => false, clock.Advance, live: false));
            Assert.Contains(Strings.T("monitor.noSources"), terminal.Output);

            var presses = 0;
            var memory = new MemorySource(() => new MemoryUsage(16L << 30, 4L << 30, 0), () => throw new InvalidOperationException("no lists"));
            Assert.Equal(0, MonitorView.Run(new(null, null, null), MetricCatalog.LoadEmbedded(), [memory], new NullLog(), clock,
                () => ++presses > 3, clock.Advance, live: false));
            Assert.Contains("—", terminal.Output);
        }
        finally { AnsiConsole.Console = previous; }
    }

    [Fact]
    public void LivePanelRedrawsUntilTheDurationEnds()
    {
        var terminal = new TestConsole().Width(160).Interactive();
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            var clock = new StepClock();
            var waits = 0;
            var memory = new MemorySource(() => new MemoryUsage(32L << 30, 16L << 30, 0), () => new MemoryStats(1, 1L << 30));
            Assert.Equal(0, MonitorView.Run(new(TimeSpan.FromSeconds(3), null, null), MetricCatalog.LoadEmbedded(), [memory], new NullLog(),
                clock, () => false, step => { waits++; clock.Advance(step); }, live: true));
            Assert.Equal(3, waits);
            Assert.Contains("50,0%", terminal.Output);
            Assert.False(Console.IsInputRedirected && MonitorView.KeyPressed());
        }
        finally { AnsiConsole.Console = previous; }
    }

    [Fact]
    public void TenMinutesOfSamplingKeepEverySeriesBounded()
    {
        var clock = new StepClock();
        var gpus = Enumerable.Range(0, 4).ToDictionary(index => $"GPU {index}", index => new GpuSensors(50 + index, index, 0, 1L << 30));
        var sources = new ITelemetrySource[]
        {
            new MemorySource(() => new MemoryUsage(32L << 30, 8L << 30, 0), () => new MemoryStats(1, 2)),
            new NvmlSource(() => gpus)
        };
        using var host = new TelemetryHost(MetricCatalog.LoadEmbedded(), sources, TelemetryHost.MonitorBudget, new NullLog(), clock, capacity: 600);
        host.Start();
        for (var second = 0; second < 600; second++)
        {
            host.Sample();
            clock.Advance(MonitorView.Interval);
        }
        var before = host.Session.Report();
        for (var second = 0; second < 600; second++)
        {
            host.Sample();
            clock.Advance(MonitorView.Interval);
        }
        var after = host.Session.Report();
        Assert.Equal(before.Count, after.Count);
        Assert.Equal(MemorySource.Description.MetricIds.Count + 4 * NvmlSource.Description.MetricIds.Count, after.Count);
        Assert.All(after, report => Assert.Equal(600, report.Statistics?.Count ?? 600));
    }

    [Theory]
    [InlineData(null, "ms", "—")]
    [InlineData(1073741824d, "bytes", "1,00 GiB")]
    [InlineData(1048576d, "bytes/s", "1,0 MiB/s")]
    [InlineData(2500000000d, "bits/s", "2.500 Mbit/s")]
    [InlineData(1d, "state", "sim")]
    [InlineData(0d, "state", "não")]
    [InlineData(12.345, "ms", "12,35 ms")]
    [InlineData(144.4, "fps", "144 fps")]
    public void ValuesUseTheUnitOfTheMetric(double? value, string unit, string expected)
    {
        Assert.Equal(expected, MonitorView.Format(value, unit));
    }

    private sealed class StepClock : TimeProvider
    {
        private long _ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => _ticks;
        public override DateTimeOffset GetUtcNow() => DateTimeOffset.UnixEpoch.AddTicks(_ticks);
        public void Advance(TimeSpan step) => _ticks += step.Ticks;
    }

    private sealed class FixtureBatteryReader(BatteryTelemetryReading reading) : IBatteryTelemetryReader
    {
        public int Stopped { get; private set; }
        public bool Start() => true;
        public BatteryTelemetryReading Read() => reading;
        public void Stop() => Stopped++;
    }

    private sealed class FixtureFrameRateSampler(LiveFrameRateReading reading) : ILiveFrameRateSampler
    {
        public int Disposed { get; private set; }
        public LiveFrameRateReading Sample() => reading;
        public void Dispose() => Disposed++;
    }

    private sealed class FixtureEncoderSource : ITelemetrySource
    {
        public static readonly TelemetrySourceDescriptor SourceDescription = new("fixture-encoder", ["ST-01"],
            new(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(1)));
        public TelemetrySourceDescriptor Descriptor => SourceDescription;
        public bool Start() => true;
        public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) =>
            [new("ST-01", timestamp, 97, "fixture VideoEncode", MetricQuality.Measured, "adapter-1")];
        public void Stop() { }
    }

    private sealed class FixtureObsStatusSource : ITelemetrySource, IObsStreamStatusProvider
    {
        public static readonly TelemetrySourceDescriptor SourceDescription = new("fixture-obs", ["ST-02"],
            new(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(1)));
        private int _ticks;
        public TelemetrySourceDescriptor Descriptor => SourceDescription;
        public ObsStreamStatus? LatestStreamStatus { get; private set; }
        public bool Start() => true;
        public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
        {
            var skipped = 5 + ++_ticks;
            LatestStreamStatus = new(timestamp, true, false, 0.2, skipped, 100);
            return ObsWebSocketMetrics.Samples(new(0, skipped), timestamp);
        }
        public void Stop() { }
    }

    private sealed class FixtureStreamingGpuReader : IStreamingGpuProcessReader
    {
        public int ReadCalls { get; private set; }
        public int Disposed { get; private set; }
        public bool Start() => true;
        public IReadOnlyList<StreamingGpuProcessReading> Read()
        {
            ReadCalls++;
            return [new(1, "obs64", "0x0_0x1", 15, PriorityLevel.Normal),
                new(2, "cs2", "0x0_0x1", 60, PriorityLevel.Normal)];
        }
        public void Dispose() => Disposed++;
    }
}
