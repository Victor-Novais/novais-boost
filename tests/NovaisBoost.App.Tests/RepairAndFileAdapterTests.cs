using System.Text;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;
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
        Assert.Contains("Nenhuma alteração suspeita", Render(() => RepairView.Draw(new RepairScan([], []))));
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
                new CpuInfo("CPU de teste", "Test", 8, 16, 4000),
                [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null, new PcieLink(8, 16, 3, 4)),
                    new GpuInfo("AMD Radeon(TM) Graphics", null, null, null, null, new PcieLink(1, 8, 1, 3))],
                new MemoryInfo(32L << 30, 10L << 30, [new MemoryModule("A2", 32L << 30, 6000, 4800, MemoryKind.Ddr5, null, null)]),
                new BoardInfo("Fabricante de teste", "Placa de teste", "BIOS de teste", null),
                [new DiskInfo("Disco de teste", DiskMedia.Ssd, "NVMe", DiskHealth.Healthy, 100L << 30, true)],
                [new VolumeInfo("C:", 100L << 30, 50L << 30, true)],
                [new DisplayInfo("Monitor de teste", 1920, 1080, 60, 144, DisplayConnection.Hdmi)],
                [new NetworkInfo("Rede de teste", true, true, 1_000_000_000)],
                new PowerPlanInfo(PowerPlanInfo.HighPerformance, "Alto desempenho"),
                new SystemFlags(true, true, false, false),
                [new ProcessUsage("processo-de-teste", 1, 1L << 30)],
                ["fonte de teste"], new DeepInfo(BypassIo: "BypassIO de teste"));
            var log = new NullLog();
            var first = Render(() => DiagnosticView.Run(() => pc, log, directory.FullName));
            Assert.Contains("Hardware detectado", first);
            Assert.Contains("PCIe Gen 3 x8", first);
            Assert.DoesNotContain("PCIe Gen 1 x1", first);
            Assert.Contains("processo-de-teste", first);
            Assert.Contains("fonte de teste", first);
            Assert.Contains("HDMI", first);

            var next = pc with { CapturedAt = pc.CapturedAt.AddHours(1), Displays = [] };
            var second = Render(() => DiagnosticView.Run(() => next, log, directory.FullName));
            Assert.Contains("Nota de saúde", second);
            Assert.Contains(Strings.T("history.removed", "").Trim(), second, StringComparison.Ordinal);
            Assert.Equal(2, File.ReadAllLines(Path.Combine(directory.FullName, "history.jsonl")).Length);
            Assert.NotEmpty(directory.GetFiles("diagnostico-*.json"));
        }
        finally { directory.Delete(recursive: true); }
    }

    private static TweakDefinition Repair(string id, string title) =>
        new(id, title, "Descrição", "Reparo", TweakLevel.Safe, TweakEvidence.Documented, "Baixo", false, new([], []), []);

    private static string Render(Action draw)
    {
        var test = new TestConsole().Width(140);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = test;
        try
        {
            draw();
            return test.Output;
        }
        finally { AnsiConsole.Console = previous; }
    }
}
