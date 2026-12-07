using System.Globalization;
using System.Text;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class RepairAndFileAdapterTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void RepairScanDistinguishesFindingsFromUnreadableAndCleanItems(bool bounded)
    {
        var fix = Repair("alterado", "Ajuste [detectado]");
        var unavailable = Repair("sem-acesso", "Acesso ao registro");
        var clean = Repair("normal", "Configuração normal");
        var now = new SettingChange("Valor [A]", "incorreto", "padrão");
        var scan = RepairView.Scan([fix, unavailable, clean], repair => repair.Id switch
        {
            "alterado" => [now],
            "sem-acesso" => throw new UnauthorizedAccessException("leitura [negada]"),
            _ => []
        }, new NullLog(), bounded ? TimeSpan.FromSeconds(5) : null);

        Assert.Equal(now, Assert.Single(Assert.Single(scan.Found).Changes));
        Assert.Equal(unavailable, Assert.Single(scan.Unreadable).Repair);
        using var json = CommandLineTests.Serialize(ReadOnlyCommand.RepairReport(scan));
        Assert.Equal("alterado", json.RootElement.GetProperty("found")[0].GetProperty("id").GetString());
        Assert.Equal("sem-acesso", json.RootElement.GetProperty("unreadable")[0].GetProperty("id").GetString());
        var output = Render(() => RepairView.Draw(scan));
        Assert.Contains(fix.Name, output);
        Assert.Contains(now.Target, output);
        Assert.Contains("leitura [negada]", output);
        Assert.DoesNotContain(clean.Name, output);
        Assert.Contains(Strings.T("legacy.9fa0070c0a6e2a05").Replace("[green]", "").Replace("[/]", ""),
            Render(() => RepairView.Draw(new RepairScan([], []))));
    }

    [Fact]
    public void EmbeddedRepairScreenShowsTheHistoryBasedCrashSuggestion()
    {
        var applied = DateTimeOffset.UnixEpoch.AddHours(2);
        var suggestion = new CrashAfterAdjustmentSuggestion("GPU", ["gpu-profile"], ["GPU profile"], applied, applied.AddMinutes(1));
        var output = Render(() => RepairView.Draw(new RepairScan([], []), suggestion, showTerminalHint: true));

        Assert.Contains(Strings.T("repair.crashAfterAdjustment", "GPU", applied.ToLocalTime(), suggestion.CrashAt.ToLocalTime()), output);
        Assert.Contains(Strings.T("repair.crashOpenTerminal"), output);
    }

    [Fact]
    public void GameConfigAdapterPreservesBytesOnFailureAndCanRestoreExactFile()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var path = Path.Combine(directory.FullName, "game.cfg");
            var state = new ConfigFileState(true, "240");
            var action = new ConfigFileAction(path, ConfigFormat.Cfg, null, "fps_max", "240", []);
            var adapter = new WindowsConfigFiles();
            Assert.False(adapter.Read(action).FileExists);
            Assert.Throws<FileNotFoundException>(() => adapter.Write(action, state));
            Assert.False(adapter.IsInUse(action));
            File.WriteAllText(path, "fps_max 120\r\nfps_max 90\r\n");
            var ambiguous = File.ReadAllBytes(path);
            Assert.Throws<InvalidDataException>(() => adapter.Write(action, state));
            Assert.Equal(ambiguous, File.ReadAllBytes(path));

            var before = Encoding.UTF8.GetBytes("fps_max \"120\" // keep\r\nother 42\r\n");
            File.WriteAllBytes(path, before);
            var backup = adapter.Read(action);
            adapter.Write(action, state);
            Assert.Equal("240", adapter.Read(action).Value);
            Assert.Contains("other 42", File.ReadAllText(path));
            adapter.Write(action, backup);
            Assert.Equal(before, File.ReadAllBytes(path));
            Assert.Single(directory.GetFiles());
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void BenchmarkHistoryKeepsLegacyAndNewCapturesInOrder()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            Assert.Empty(Benchmark.History(directory.FullName));
            var folder = directory.CreateSubdirectory("benchmarks");
            File.WriteAllText(Path.Combine(folder.FullName, "bad.json"), "{truncated");
            var stats = FrameAnalysis.Compute(Enumerable.Repeat(10.0, 20).ToArray());
            var end = new BenchmarkRun("after", "sample", DateTimeOffset.UnixEpoch.AddMinutes(1), stats, null);
            var start = end with
            {
                Label = "before",
                CapturedAt = DateTimeOffset.UnixEpoch,
                Stats = stats with { OnePercentLowPercentileFps = null, PointOnePercentLowPercentileFps = null }
            };
            File.WriteAllText(Path.Combine(folder.FullName, "a.json"), JsonSerializer.Serialize(end, ReportStore.Json));
            File.WriteAllText(Path.Combine(folder.FullName, "b.json"), JsonSerializer.Serialize(start, ReportStore.Json));
            var captures = Benchmark.History(directory.FullName);
            Assert.Equal(["before", "after"], captures.Select(capture => capture.Label));
            Assert.Null(captures[0].Stats.OnePercentLowPercentileFps);
            Assert.Equal(100, captures[1].Stats.OnePercentLowPercentileFps);
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void DiagnosticScreenReadsSyntheticHardwareAndPersistsOnlyItsOwnReports()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var pc = new HardwareSnapshot(DateTimeOffset.UnixEpoch,
                new OsInfo("Windows de teste", "26200", "25H2", TimeSpan.FromHours(2), FormFactor.Desktop, false),
                new CpuInfo("AMD Ryzen 7 7800X3D", "AuthenticAMD", 8, 16, 4200),
                [new GpuInfo("NVIDIA GeForce RTX 4070", "555.55", new DateOnly(2026, 1, 2), 12L << 30, true,
                        new PcieLink(8, 16, 3, 4), new GpuSensors(65, 90, 0, 6L << 30)),
                    new GpuInfo("AMD Radeon(TM) Graphics", null, null, null, null, new PcieLink(1, 8, 1, 3))],
                new MemoryInfo(32L << 30, 10L << 30, [new MemoryModule("A2", 32L << 30, 6000, 4800, MemoryKind.Ddr5, null, null)]),
                new BoardInfo("Fabricante de teste", "Placa de teste", "BIOS de teste", new DateOnly(2024, 2, 3)),
                [new DiskInfo("Disco de teste", DiskMedia.Ssd, "NVMe", DiskHealth.Healthy, 100L << 30, true)],
                [new VolumeInfo("C:", 100L << 30, 50L << 30, true)],
                [new DisplayInfo("Monitor HDMI", 1920, 1080, 60, 144, DisplayConnection.Hdmi),
                    new DisplayInfo("Monitor DP", 2560, 1440, 144, 165, DisplayConnection.DisplayPort),
                    new DisplayInfo("Monitor DVI", 1920, 1080, 60, 60, DisplayConnection.Dvi),
                    new DisplayInfo("Tela interna", 2560, 1600, 120, 165, DisplayConnection.Internal)],
                [new NetworkInfo("Ethernet de teste", true, true, 1_000_000_000),
                    new NetworkInfo("Wi-Fi de teste", false, true, 600_000_000), new NetworkInfo("Desconectada", true, false, 0)],
                new PowerPlanInfo(PowerPlanInfo.HighPerformance, "Alto desempenho"),
                new SystemFlags(true, true, false, false),
                [new ProcessUsage("processo-de-teste", 1, 1L << 30)],
                ["fonte de teste"], new DeepInfo(BypassIo: "BypassIO de teste",
                    Reliability: [new DiskReliability("Disco de teste", 42, 60, 12, 0, 1234, true)],
                    Notebook: new NotebookDiagnostics(PowerSource.Battery,
                        new BatteryHealth(1, 67, 123, 50_000, 40_000, 101, 20),
                        new HybridGraphicsInfo(true, true, InternalDisplayPath.Integrated, "fixture-MUX"),
                        ManufacturerMode: new ManufacturerModeAdvice("OEM", "Modelo", "Modo desempenho recomendado", "fixture"))));
            var log = new NullLog();
            var first = Render(() => DiagnosticView.Run(() => pc, log, directory.FullName));
            Assert.Contains(Strings.T("legacy.5122cb3af8d81305").Replace("[bold]", "").Replace("[/]", ""), first);
            Assert.Contains("PCIe Gen 3 x8", first);
            Assert.DoesNotContain("PCIe Gen 1 x1", first);
            Assert.Contains("processo-de-teste", first);
            Assert.Contains("fonte de teste", first);
            Assert.Contains("HDMI", first);
            Assert.Contains("Wi-Fi de teste", first);
            Assert.Contains("desgaste 20%", first);
            Assert.Contains("Modo desempenho recomendado", first);

            var next = pc with { CapturedAt = pc.CapturedAt.AddHours(1), Displays = [] };
            var second = Render(() => DiagnosticView.Run(() => next, log, directory.FullName));
            LocalizedAssert.Contains("Nota de saúde", "Health score", second);
            Assert.Contains(Strings.T("history.removed", "").Trim(), second, StringComparison.Ordinal);
            Assert.Equal(2, File.ReadAllLines(Path.Combine(directory.FullName, "history.jsonl")).Length);
            Assert.NotEmpty(directory.GetFiles("diagnostico-*.json"));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Theory]
    [InlineData(false, 100, "O processador manteve", "The CPU maintained")]
    [InlineData(false, 80, "Processador limitado sob carga", "Processor limited under load")]
    [InlineData(true, 80, "", "")]
    public void NotebookDiagnosticsDisplaysReadingsAndConfirmsCpuLoadBeforeCollecting(bool redirected, int limit,
        string explanationPortuguese, string explanationEnglish)
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Os = fixture.Hardware.Os with { FormFactor = FormFactor.Laptop, FormFactorOverrideIgnored = true },
            Cpu = new CpuInfo("AMD Ryzen 7 7840HS", "AuthenticAMD", 8, 16, 3800),
            Displays = [new DisplayInfo("Painel interno", 1920, 1200, 120, 120, DisplayConnection.Internal),
                new DisplayInfo("Tela externa", 1920, 1080, 60, 60, DisplayConnection.DisplayPort)],
            Deep = new DeepInfo(Notebook: new NotebookDiagnostics(PowerSource.Battery,
                new BatteryHealth(1, 78, 92, 50_000, 45_000, 140, 10),
                new HybridGraphicsInfo(true, true, InternalDisplayPath.Integrated, "fixture MUX"),
                ManufacturerMode: new ManufacturerModeAdvice("Fixture", "model", "fixture mode", "fixture manual")))
        };
        var app = fixture.Create([]);
        var durations = new List<TimeSpan>();
        var output = ConsoleReviewTests.Draw(_ => DiagnosticView.Run(app, redirected, duration =>
        {
            durations.Add(duration);
            return new CpuLoadSample(20, 100, limit, 98);
        }), app, "S\n", width: 190);

        Assert.Contains("78%", output);
        Assert.Contains("~92 min", output);
        Assert.Contains("fixture MUX", output);
        Assert.Contains("fixture mode", output);
        Assert.Contains("DisplayPort", output);
        Assert.Contains(Strings.T("formFactor.overrideIgnored"), output);
        if (redirected)
            Assert.Empty(durations);
        else
        {
            Assert.Equal(TimeSpan.FromSeconds(20), Assert.Single(durations));
            LocalizedAssert.Contains(explanationPortuguese, explanationEnglish, output);
        }
        Assert.Single(Directory.EnumerateFiles(Path.Combine(fixture.Directory, "reports"), "diagnostico-*.json"));
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void DiagnosticHtmlExportUsesTheRequestedTimestampAndOnlyWritesInsideItsDirectory()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var pc = new HardwareSnapshot(DateTimeOffset.UnixEpoch,
                new OsInfo("Windows de teste", "26200", "25H2", TimeSpan.Zero, FormFactor.Desktop, false),
                null, [], null, null, [], [], [], [], null, new SystemFlags(null, null, null, null), [], []);
            var report = DiagnosticView.Evaluate(pc, new NullLog());

            var saved = DiagnosticView.SaveHtml(report, pc, directory.FullName,
                new DateTimeOffset(2026, 12, 5, 12, 0, 0, TimeSpan.Zero));

            Assert.Equal(Path.Combine(directory.FullName, "diagnostico-20261205-120000.html"), saved);
            Assert.Contains("Windows de teste 25H2 (build 26200)", File.ReadAllText(saved));
            Assert.Equal([saved], directory.GetFiles().Select(file => file.FullName));
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void SingleCaptureAndComparisonShowBothLowDefinitionsAndTheStutterClasses()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var samples = Enumerable.Repeat(new FrameSample(5, 4, 4.8, 12, 20), 100)
                .Append(new FrameSample(35, 4, 4, 17, 25)).ToArray();
            var stats = FrameAnalysis.Compute(samples);
            var before = new BenchmarkRun("antes", "Jogo [teste]", DateTimeOffset.UnixEpoch, stats, null, [5, 35, 5],
                [new MetricSample("EN-01", DateTimeOffset.UnixEpoch, 3.2, "PresentMon + battery discharge")]);
            var after = before with { Label = "depois", CapturedAt = DateTimeOffset.UnixEpoch.AddMinutes(5),
                Telemetry = [new MetricSample("EN-01", DateTimeOffset.UnixEpoch.AddMinutes(5), 3.6, "PresentMon + battery discharge")] };
            var folder = directory.CreateSubdirectory("benchmarks");
            File.WriteAllText(Path.Combine(folder.FullName, "before.json"), JsonSerializer.Serialize(before, ReportStore.Json));
            File.WriteAllText(Path.Combine(folder.FullName, "after.json"), JsonSerializer.Serialize(after, ReportStore.Json));
            var app = AppServices.Create(directory.FullName, new NullLog(), "fixture");
            var view = new Views(app, new ConsoleUi(app));
            var comparison = Render(view.Benchmark, "5\n");
            var capture = Render(() => Views.DrawRun(before));
            foreach (var metric in new[] { BenchmarkMetric.OnePercentLowFps, BenchmarkMetric.PointOnePercentLowFps,
                         BenchmarkMetric.OnePercentLowPercentileFps, BenchmarkMetric.PointOnePercentLowPercentileFps })
            {
                Assert.Contains(BenchmarkSession.Name(metric), comparison);
                Assert.Contains(BenchmarkSession.Name(metric), capture);
            }
            Assert.Contains(Strings.T("benchmark.severe"), comparison);
            Assert.Contains(Strings.T("benchmark.stutters", 0, 0, 1), capture);
            LocalizedAssert.Contains("latência do PC", "PC latency", capture);
            Assert.Contains("Jogo [teste]", comparison);
            Assert.Contains(Strings.T("benchmark.fpsPerWatt"), comparison);
            Assert.Contains("3.20", comparison);
            Assert.Contains("3.60", comparison);
            Assert.Null(app.Snapshots.GetActive());
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void CaptureShowsFrameInsightsLatencyBreakdownAndFrameRules()
    {
        var samples = Enumerable.Range(0, 100).Select(index => new FrameSample(index % 2 == 0 ? 6 : 9, 3, 5)
        {
            GpuLatencyMs = 16, GpuTimeMs = 5, DisplayLatencyMs = 30, Displayed = index % 10 != 0
        }).ToArray();
        var insights = FrameInsightAnalysis.Compute(samples);
        var run = new BenchmarkRun("antes", "Jogo", DateTimeOffset.UnixEpoch, FrameAnalysis.Compute(samples), null, Insights: insights);
        var screen = Render(() => Views.DrawRun(run));
        Assert.Contains(Strings.T("frames.latency", 3d, 13d, 5d, 9d, 30d).Trim(), screen);
        Assert.Contains(Strings.T("frames.queueTitle", insights.RenderQueueFrames!.Value), screen);
        Assert.Contains(Strings.T("frames.droppedTitle", 10d), screen);
        Assert.Contains(Strings.T("frames.pacingTitle", insights.PacingMs), screen);
        var plain = Render(() => Views.DrawRun(run with { Insights = null }));
        Assert.DoesNotContain(Strings.T("frames.queueTitle", insights.RenderQueueFrames!.Value), plain);
    }

    [Fact]
    public void CaptureShowsLikelyProcessForEveryKnownSpikeAndMarksCorrelation()
    {
        var samples = Enumerable.Repeat(new FrameSample(8), 20).ToArray();
        var run = new BenchmarkRun("antes", "Jogo", DateTimeOffset.UnixEpoch, FrameAnalysis.Compute(samples), null,
            SpikeAttributions:
            [new FrameSpikeAttribution(3, 0.4, 36, "updater", 14, 2 * 1_048_576),
             new FrameSpikeAttribution(8, 1.1, 50, null, null, null)]);

        var screen = Render(() => Views.DrawRun(run));

        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        Assert.Contains(Strings.T("benchmark.spikeAttribution", 4, "updater", 14d.ToString("0.0", culture) + "%",
            2d.ToString("0.00", culture) + " MiB/s", 36d.ToString("0.0", culture)).Trim(), screen);
        Assert.Contains(Strings.T("benchmark.spikeAttributionUnavailable", 9, 50d).Trim(), screen);
    }

    [WindowsFact]
    public void CompletedProofWritesAReportAndEvidenceWithoutRecapturingOrReapplying()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var tools = directory.CreateSubdirectory("tools");
            File.WriteAllText(Path.Combine(tools.FullName, PresentMonTool.FileName), "fixture, not an executable");
            var folder = directory.CreateSubdirectory("benchmarks");
            var statePath = Path.Combine(folder.FullName, "prova-em-andamento.json");
            const string fixtureId = "test-benchmark";
            var baseline = new BenchmarkRun("antes", "Jogo [teste]", DateTimeOffset.UnixEpoch,
                FrameAnalysis.Compute(Enumerable.Repeat(10d, 20).ToArray()), null, [10, 10, 10]);
            var improved = baseline with { Label = "depois", Stats = FrameAnalysis.Compute(Enumerable.Repeat(8d, 20).ToArray()),
                Timeline = [8, 8, 8] };
            var state = new ProofState(baseline.Game, "fixture.exe", "Categoria de teste", 3, 60, DateTimeOffset.UnixEpoch,
                [baseline, baseline, baseline], [improved, improved, improved], [fixtureId], ["Ajuste de teste"]);
            File.WriteAllText(statePath, JsonSerializer.Serialize(state, ReportStore.Json));
            var app = AppServices.Create(directory.FullName, new NullLog(), "fixture");
            var output = Render(new ProofView(app, new ConsoleUi(app)).Run, "C\n\nN\n");

            Assert.Contains("Ganho real", output);
            Assert.False(File.Exists(statePath));
            var evidence = Assert.Single(app.LocalEvidence.Entries);
            Assert.Equal(fixtureId, evidence.TweakId);
            Assert.Equal(Verdict.RealGain, evidence.Verdict);
            var path = Assert.IsType<string>(ProofView.LatestReport(directory.FullName, userReportsDirectory: null));
            var html = System.Net.WebUtility.HtmlDecode(File.ReadAllText(path));
            Assert.Contains(Strings.T("runReport.section.identification"), html);
            Assert.Contains("Ajuste de teste", html);
            var benchmarkPath = Assert.Single(Directory.EnumerateFiles(Path.Combine(directory.FullName, "reports"), "benchmark-*.html"));
            var benchmarkHtml = System.Net.WebUtility.HtmlDecode(File.ReadAllText(benchmarkPath));
            Assert.Contains(BenchmarkSession.Name(BenchmarkMetric.PointOnePercentLowPercentileFps), benchmarkHtml);
            Assert.Contains("<svg", benchmarkHtml);
            Assert.Null(app.Snapshots.GetActive());
        }
        finally { directory.Delete(recursive: true); }
    }

    [Fact]
    public void SettingsMenuWritesTheSelectedOptionOnlyToItsFixtureDirectory()
    {
        var directory = Directory.CreateTempSubdirectory();
        var language = Strings.Language;
        try
        {
            var original = new AppSettings(new GuardianSettings(GameCpuSets: true, ObsCpuSets: true), Language: language);
            original.Save(directory.FullName);
            var app = AppServices.Create(directory.FullName, new NullLog(), "fixture");
            var output = Render(new SettingsView(app).Run, "1\n0\n");
            Assert.Contains(Strings.T("settings.saved"), output);
            Assert.Equal(PriorityLevel.High, app.Settings.GuardianOrDefault.GamePriority);
            Assert.True(app.Settings.GuardianOrDefault.GameCpuSets);
            Assert.True(app.Settings.GuardianOrDefault.ObsCpuSets);
            Assert.Equal(language, app.Settings.Language);
            Assert.Single(directory.GetFiles());
        }
        finally
        {
            Strings.Use(language);
            directory.Delete(recursive: true);
        }
    }

    [Fact]
    public void CliHelpVersionAndJsonErrorsExitBeforeAnySystemAction()
    {
        var previousOut = Console.Out;
        var previousEncoding = Console.OutputEncoding;
        var language = Strings.Language;
        using var stdout = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        Console.SetOut(stdout);
        try
        {
            Assert.Equal(0, Program.Main(["--versao"]));
            Assert.Contains(Program.Version, stdout.ToString());
            stdout.GetStringBuilder().Clear();
            var help = Render(() => Assert.Equal(0, Program.Main(["--ajuda"])));
            Assert.Contains("--doctor", help + stdout);
            Assert.Contains("--reparar", help + stdout);
            Assert.Contains("--teste-aplicacao [--confirmar]", help + stdout);
            stdout.GetStringBuilder().Clear();
            Assert.Equal(2, Program.Main(["--json", "--diagnostico", "--doctor"]));
            using var error = JsonDocument.Parse(stdout.ToString());
            Assert.False(string.IsNullOrWhiteSpace(error.RootElement.GetProperty("error").GetString()));
        }
        finally
        {
            Console.OutputEncoding = previousEncoding;
            Console.SetOut(previousOut);
            Strings.Use(language);
        }
    }

    [WindowsFact]
    public void CleanupPreviewCountsOnlyEligibleFixtureFilesAndKeepsThemInPlace()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var old = Path.Combine(directory.FullName, "old.log");
            var recent = Path.Combine(directory.FullName, "recent.log");
            var unrelated = Path.Combine(directory.FullName, "old.txt");
            File.WriteAllText(old, "1234");
            File.WriteAllText(recent, "recent");
            File.WriteAllText(unrelated, "skip");
            File.SetLastWriteTimeUtc(old, DateTime.UtcNow.AddDays(-5));
            File.SetLastWriteTimeUtc(unrelated, DateTime.UtcNow.AddDays(-5));
            var target = new CleanupTarget("Logs da simulação", directory.FullName, 3, Pattern: "*.log", Recursive: false);
            var missing = target with { Path = Path.Combine(directory.FullName, "missing") };
            var root = target with { Path = Path.GetPathRoot(directory.FullName)! };
            var result = Assert.Single(Cleaner.Run([missing, root, target], dryRun: true, new NullLog()));
            Assert.Equal(target, result.Target);
            Assert.Equal(1, result.Files);
            Assert.Equal(4, result.Bytes);
            Assert.Equal(0, result.Skipped);
            Assert.Equal(3, directory.GetFiles().Length);
        }
        finally { directory.Delete(recursive: true); }
    }

    private static TweakDefinition Repair(string id, string title) =>
        new(id, title, "Descrição", "Reparo", TweakLevel.Safe, TweakEvidence.Documented, "Baixo", false, new([], []), []);

    private static string Render(Action draw, string input = "")
    {
        var test = new TestConsole().Width(140);
        var previous = AnsiConsole.Console;
        var previousIn = Console.In;
        using var reader = new StringReader(input);
        AnsiConsole.Console = test;
        Console.SetIn(reader);
        try
        {
            draw();
            return test.Output;
        }
        finally
        {
            AnsiConsole.Console = previous;
            Console.SetIn(previousIn);
        }
    }
}
