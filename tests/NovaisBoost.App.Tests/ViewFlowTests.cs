using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ViewFlowTests
{
    [Fact]
    public void ScheduleMenuRegistersRemovesAndPreviewsCleanupWithExplicitConsent()
    {
        using var fixture = new MenuFixture();
        var scheduler = new Scheduler();
        var view = new Tools();
        var app = fixture.Create([], bootSystem: scheduler, viewTools: view);

        var text = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "6\nA\n6\nR\n6\nL\nN\n6\nL\nS\n0\n");

        LocalizedAssert.Contains("Todas as tarefas foram ativadas", "All tasks were enabled", text);
        LocalizedAssert.Contains("Tarefas removidas", "Tasks removed", text);
        LocalizedAssert.Contains("temporários de teste", "temporary files", text);
        LocalizedAssert.Contains("arquivo(s) em uso", "file(s) in use", text);
        Assert.Equal(Schedules.All.Select(item => item.Id), scheduler.Registered);
        Assert.Equal(scheduler.Registered, scheduler.Removed);
        Assert.Equal([true, true, false], view.CleanupCalls);
        Assert.Null(app.Snapshots.GetActive());
    }

    [Fact]
    public void GuardianMenuReviewsStartupProgramsAndOnlyClosesAConfirmedProcess()
    {
        using var fixture = new MenuFixture();
        var tools = new Tools();
        var app = fixture.Create([], bootSystem: new Scheduler(), viewTools: tools);

        var text = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "5\n1\n1\nN\n5\n1\n1\nS\n5\n2\n1\nA\nS\n0\n");

        Assert.Contains("Programas fechados", text);
        Assert.Equal("OneDrive", Assert.Single(tools.Closed));
        Assert.Contains("Programa de teste", text);
        Assert.Equal(["restore-point", "write:Programa de teste"], fixture.Events);
        Assert.Equal(RegistryValueType.Binary, fixture.Values["Programa de teste"].Kind);
        Assert.NotNull(app.Snapshots.GetActive());
    }

    [Fact]
    public void ProfilesAndGameMenuShowRecommendationsAndOnlyChangeTheSelectedFixtureFile()
    {
        using var fixture = new MenuFixture();
        var cs = DataCatalog.Games().Single(game => game.Id == "cs2");
        var installed = new InstalledGame(cs, Path.Combine(fixture.Directory, "cs2.exe"));
        var file = Path.Combine(fixture.Directory, "sample.cfg");
        File.WriteAllText(file, "fps_max 100\nvsync 1\n");
        var definition = new PresetFile("sample.cfg", ConfigFormat.Cfg,
            [new(null, "fps_max", GamePresets.FrameCapToken, "limite de quadros"), new(null, "vsync", "0", "V-Sync")]);
        var preset = new GamePreset(cs.Id, cs.Name, ["fixture-not-running"], true, TweakEvidence.Documented,
            null, "2026-12-03", [], "Fixture de teste", [definition]);
        var tools = new Tools { Presets = [(preset, [new ResolvedPresetFile(definition, file)])] };
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("AMD Ryzen 7 7800X3D", "AuthenticAMD", 8, 16, 4200),
            Displays = [new DisplayInfo("Monitor teste", 1920, 1080, 144, 144)]
        };
        new AppSettings(Pc: new PcSettings(750, PsuRating.Gold)).Save(fixture.Directory);
        var app = fixture.Create([], [installed], viewTools: tools, configs: new WindowsConfigFiles());

        var text = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "3\n4\nS\nN\nA\nS\n0\n");

        Assert.Contains("AMD Ryzen X3D (1 CCD)", text);
        LocalizedAssert.Contains("Fonte informada: 750 W", "Source informed: 750 W", text);
        LocalizedAssert.Contains("Checklist de BIOS", "BIOS checklist", text);
        LocalizedAssert.Contains("sem VRR", "without VRR", text);
        Assert.Contains(cs.Name, text);
        Assert.Equal("fps_max 100\nvsync 0\n", File.ReadAllText(file));
        Assert.NotNull(app.Snapshots.GetActive());
        Assert.Empty(fixture.Values);
    }

    [Fact]
    public void AntiCheatReviewShowsTheRelevantReleaseAndStaleSource()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var apex = DataCatalog.Games().Single(game => game.Id == "apex");
        var oldRelease = new InstalledGame(apex, "r5apex.exe", "PC < 2026-09-29");
        var result = ConsoleReviewTests.Draw(
            _ => Views.DrawAntiCheat([oldRelease], new DateOnly(2027, 1, 4)), app, "");
        Assert.Contains("Easy Anti-Cheat", result);
        Assert.Contains("javelin-anticheat-announcement", result);
        var current = oldRelease with { Release = null };
        result = ConsoleReviewTests.Draw(
            _ => Views.DrawAntiCheat([current], new DateOnly(2026, 12, 3)), app, "");
        Assert.Contains("EA Javelin", result);
        Assert.DoesNotContain("javelin-anticheat-announcement", result);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void GamesScreenShowsVendorAndStreamingGuidanceUsingOnlyFakes()
    {
        using var fixture = new MenuFixture();
        var definitions = DataCatalog.Games().ToDictionary(game => game.Id);
        var games = new[]
        {
            new InstalledGame(definitions["cs2"], Path.Combine(fixture.Directory, "cs2.exe")),
            new InstalledGame(definitions["obs"], Path.Combine(fixture.Directory, "obs64.exe"))
        };
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("AMD Ryzen 7 7800X3D", "AuthenticAMD", 8, 16, 4200),
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, 12L << 30, true),
                new GpuInfo("AMD Radeon RX 9070", null, null, 16L << 30, true)],
            Displays = [new DisplayInfo("Monitor teste", 2560, 1440, 144, 240)]
        };
        var tools = new Tools { NvidiaAvailable = true, UploadSpeed = 50 };
        var app = fixture.Create([], games, viewTools: tools,
            cpuTopologyReader: () => new CpuTopology([], new Dictionary<byte, long> { [0] = 96L << 20, [1] = 32L << 20 }));

        var output = ConsoleReviewTests.Draw(_ => new Views(app, new ConsoleUi(app)).Games(), app, "N\nS\n", width: 260);

        Assert.Contains("cs2.exe", output);
        Assert.Contains(Strings.T("vendorGpu.adlxManual"), output);
        Assert.Contains("NVENC AV1", output);
        Assert.Contains($"Upload: {50d:0.0} Mbps", output);
        Assert.Contains("E-cores", output);
        Assert.Contains(Strings.T("streaming.profileMetricsTitle"), output);
        Assert.Contains(Strings.T("streaming.profileMetric.encoder"), output);
        Assert.Contains(Strings.T("streaming.profileMetric.obs"), output);
        Assert.Contains(Strings.T("streaming.profileMetric.cost"), output);
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4070", GpuVendor.Nvidia, "NVENC AV1")]
    [InlineData("NVIDIA GeForce RTX 3070", GpuVendor.Nvidia, "NVENC H.264")]
    [InlineData("AMD Radeon RX 7800 XT", GpuVendor.Amd, "AMF AV1/HEVC")]
    [InlineData("Intel Arc A770", GpuVendor.Intel, "QuickSync AV1")]
    [InlineData("Unknown display adapter", GpuVendor.Other, "Use o codificador da GPU")]
    public void EncoderAdviceCoversEveryVendor(string name, GpuVendor vendor, string expected)
    {
        Assert.Equal(vendor, new GpuInfo(name, null, null, null, null).Vendor);
        if (vendor == GpuVendor.Other)
            Assert.Equal(Strings.T("legacy.f1c5c4b783a0f2d4"), Views.EncoderAdvice(new GpuInfo(name, null, null, null, null)));
        else
            Assert.Contains(expected, Views.EncoderAdvice(new GpuInfo(name, null, null, null, null)));
    }

    [Fact]
    public void GuardianScheduleToggleUsesOnlyTheFakeScheduler()
    {
        using var fixture = new MenuFixture();
        var scheduler = new Scheduler();
        var app = fixture.Create([], bootSystem: scheduler);

        var output = ConsoleReviewTests.Draw(_ => new Views(app, new ConsoleUi(app)).Guardian(), app, "4\n");

        Assert.Contains(Strings.T("legacy.a04a8d3887d7d778", Strings.T("guardian.disabled")), output);
        Assert.Equal(["guardian"], scheduler.Registered);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void BiosGuideShowsTheExampleManualAndRemainsReadOnly()
    {
        using var fixture = new MenuFixture();
        var board = new BoardInfo("ASUS", "PRIME B550M-A", "3607", null);
        var app = fixture.Create([]);
        var output = ConsoleReviewTests.Draw(_ => Views.DrawBiosGuide(board), app, "", width: 260);
        Assert.Contains("PRIME B550M-A (AM4)", output);
        Assert.Contains("Advanced > PCI Subsystem Settings", output);
        Assert.Contains("dlcdnets.asus.com", output);
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData(FormFactor.Desktop)]
    [InlineData(FormFactor.Laptop)]
    public void DriverGuideShowsOnlyReferencesAppropriateForThisPc(FormFactor form)
    {
        using var fixture = new MenuFixture();
        var pc = fixture.Hardware with
        {
            Os = fixture.Hardware.Os with { FormFactor = form },
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", "32.0.16.2140", null, null, null),
                new GpuInfo("Unknown Adapter", null, null, null, null, PciId: new(0x1234, 0x5678))]
        };
        var screen = ConsoleReviewTests.Draw(_ => Views.DrawDriverGuide(pc), fixture.Create([]), "", width: 260);
        Assert.Contains("32.0.16.2140", screen);
        Assert.Contains("nvidia.com/en-us/drivers", screen);
        Assert.Contains("nvidia.custhelp.com", screen);
        Assert.Equal(form == FormFactor.Desktop, screen.Contains("621.47", StringComparison.Ordinal));
        Assert.DoesNotContain("Unknown Adapter", screen);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void BenchmarkMenuShowsDriverLatencyPollingQuickBenchAndCaptureFromFakes()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tools = new Tools();
        var app = fixture.Create([], viewTools: tools);
        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app,
            "7\n2\nS\n7\n3\n7\n7\nS\n7\n8\nS\n7\n4\nfixture.exe\n\nS\n0\n");

        Assert.Contains("fixture.sys", output);
        Assert.Contains(Strings.T("kernel.usb", "USBXHCI.SYS", 90d), output);
        Assert.Contains(Strings.T("kernel.scheduling", 25d, 25d, 0d), output);
        Assert.Contains(Strings.T("legacy.2ce55618dd3afdb6"), output);
        LocalizedAssert.Contains("CPU · 1 núcleo", "CPU · 1 core", output);
        LocalizedAssert.Contains("Polling medido", "Polling measured", output);
        Assert.Contains("fixture.exe", output);
        Assert.Equal("fixture.exe:antes:0", Assert.Single(tools.Captures));
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void BenchmarkProofCapturesBothSidesAndWritesEvidenceAfterTheReviewedFakeChange()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tools = new Tools();
        var app = fixture.Create([MenuFixture.Tweak("proof", "Ajuste de teste")], viewTools: tools);

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app,
            "7\n1\nfixture.exe\n1\n3\nS\nS\nS\nA\nS\nS\nS\nS\n\nN\n0\n");

        Assert.Contains("Ganho real", output);
        Assert.Equal(6, tools.Captures.Count);
        Assert.StartsWith("fixture.exe:prova-antes-1:", tools.Captures[0]);
        Assert.StartsWith("fixture.exe:prova-depois-3:", tools.Captures[^1]);
        Assert.Equal(["restore-point", "write:proof"], fixture.Events);
        Assert.Equal("proof", Assert.Single(app.LocalEvidence.Entries).TweakId);
        Assert.NotNull(ProofView.LatestReport(fixture.Directory, userReportsDirectory: null));
    }

    [Fact]
    public void BenchmarkProofResumesAndCanRevertItsOwnChangeAfterARegression()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tweak = MenuFixture.Tweak("proof", "Ajuste de teste");
        var app = fixture.Create([tweak], viewTools: new Tools());
        app.Engine.Apply(tweak, dryRun: false);
        var folder = Directory.CreateDirectory(Path.Combine(fixture.Directory, "benchmarks"));
        var statePath = Path.Combine(folder.FullName, "prova-em-andamento.json");
        var good = new BenchmarkRun("antes", "Jogo", DateTimeOffset.UnixEpoch,
            FrameAnalysis.Compute(Enumerable.Repeat(5d, 20).ToArray()), null);
        var worse = good with { Label = "depois", Stats = FrameAnalysis.Compute(Enumerable.Repeat(10d, 20).ToArray()) };
        var state = new ProofState("Jogo", "fixture.exe", tweak.Category, 3, 60, DateTimeOffset.UnixEpoch, [good, good, good],
            [worse, worse, worse], [tweak.Id], [tweak.Name]);
        File.WriteAllText(statePath, System.Text.Json.JsonSerializer.Serialize(state, ReportStore.Json));

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "7\n1\nC\nS\nS\n\nN\n0\n");

        LocalizedAssert.Contains("Teste em andamento", "Test in progress", output);
        LocalizedAssert.Contains("Piorou", "Got worse", output);
        LocalizedAssert.Contains("Grupo revertido", "Group reverted", output);
        Assert.Equal(Verdict.Worse, Assert.Single(app.LocalEvidence.Entries).Verdict);
        Assert.Null(app.Snapshots.GetActive());
        Assert.False(File.Exists(statePath));
        Assert.Empty(fixture.Values);
    }

    [Fact]
    public void ProofRetriesFailedCaptureAndKeepsTheCompletedRoundWhenPaused()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tools = new Tools { CaptureFailures = 1 };
        var app = fixture.Create([MenuFixture.Tweak("proof", "Ajuste de teste")], viewTools: tools);
        var output = ConsoleReviewTests.Draw(ui => new ProofView(app, ui).Run(), app, "fixture.exe\n1\n1\nS\nS\nS\nN\n");

        Assert.Contains("fixture capture failed", output);
        Assert.Contains(Strings.T("legacy.455a5fbd4d568dd2").Replace("[grey]", "").Replace("[/]", ""), output);
        var expected = FormattableString.Invariant($"fixture.exe:prova-antes-1:{BenchmarkSession.WarmupSeconds}");
        Assert.Equal([expected, expected], tools.Captures);
        var state = ReadProof(fixture.Directory);
        Assert.Equal(3, state.Rounds);
        Assert.Single(state.Before);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void ProofWaitsForRebootBeforeCapturingAfter()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tweak = MenuFixture.Tweak("proof", "Ajuste de teste") with { RequiresReboot = true };
        var tools = new Tools();
        var scheduler = new Scheduler();
        var app = fixture.Create([tweak], viewTools: tools, bootSystem: scheduler);

        var output = ConsoleReviewTests.Draw(ui => new ProofView(app, ui, _ => false).Run(), app, "fixture.exe\n1\n3\nS\nS\nS\nA\nS\n");

        LocalizedAssert.Contains("Reinicie o PC", "Restart your PC", output);
        Assert.Equal(3, tools.Captures.Count);
        Assert.True(ReadProof(fixture.Directory).NeedsReboot);
        Assert.Equal(["protecao-boot", "protecao-logon"], scheduler.Registered);
        Assert.Equal(["restore-point", "write:proof"], fixture.Events);
    }

    [Theory]
    [InlineData("0", false)]
    [InlineData("D", true)]
    public void ExistingProofCanBeLeftPausedOrDiscardedWithoutChangingSettings(string choice, bool discard)
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tools = new Tools();
        var app = fixture.Create([], viewTools: tools);
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(fixture.Directory, "benchmarks")).FullName, "prova-em-andamento.json");
        var state = new ProofState("Jogo", "fixture.exe", "CPU", 3, 60, DateTimeOffset.UnixEpoch, [], []);
        File.WriteAllText(path, System.Text.Json.JsonSerializer.Serialize(state, ReportStore.Json));

        ConsoleReviewTests.Draw(ui => new ProofView(app, ui).Run(), app, choice + "\n");

        Assert.Equal(!discard, File.Exists(path));
        Assert.Empty(tools.Captures);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void CorruptProofIsDiscardedAndAnEmptyGroupDoesNotStartACapture()
    {
        using var fixture = new MenuFixture();
        InstallPresentMonFixture(fixture.Directory);
        var tools = new Tools();
        var app = fixture.Create([], viewTools: tools);
        var path = Path.Combine(Directory.CreateDirectory(Path.Combine(fixture.Directory, "benchmarks")).FullName, "prova-em-andamento.json");
        File.WriteAllText(path, "{");

        var output = ConsoleReviewTests.Draw(ui => new ProofView(app, ui).Run(), app, "fixture.exe\n");

        Assert.Contains(Strings.T("legacy.68d0e5227bb2ee72").Replace("[green]", "").Replace("[/]", ""), output);
        Assert.False(File.Exists(path));
        Assert.Empty(tools.Captures);
        Assert.Empty(fixture.Events);
    }

    private static ProofState ReadProof(string directory)
    {
        var path = Path.Combine(directory, "benchmarks", "prova-em-andamento.json");
        return Assert.IsType<ProofState>(System.Text.Json.JsonSerializer.Deserialize<ProofState>(File.ReadAllText(path), ReportStore.Json));
    }

    [Fact]
    public void RepairMenuCanRejectAReviewThenBackUpAndApplyTheApprovedMitigationRepair()
    {
        using var fixture = new MenuFixture();
        fixture.Values["FeatureSettingsOverride"] = RegistryValue.From(RegistryValueType.Dword, 3);
        fixture.Values["Win32PrioritySeparation"] = RegistryValue.From(RegistryValueType.Dword, 2);
        fixture.Values["SystemResponsiveness"] = RegistryValue.From(RegistryValueType.Dword, 20);
        fixture.Values["EnableLUA"] = RegistryValue.From(RegistryValueType.Dword, 1);
        var scheduler = new Scheduler();
        var app = fixture.Create([], bootSystem: scheduler, viewTools: new Tools());
        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "10\nN\n10\nS\nA\nS\n\n0\n");

        Assert.Contains("Proteções do processador", output);
        Assert.DoesNotContain("FeatureSettingsOverride", fixture.Values.Keys);
        Assert.Equal(["restore-point", "write:FeatureSettingsOverride"], fixture.Events);
        Assert.Equal(["repair-cpu-mitigations"], Assert.IsType<SnapshotInfo>(app.Snapshots.GetActive()).TweakIds);
        Assert.Contains(Schedules.BootGuard.Id, scheduler.Registered);
    }

    [Fact]
    public void GamesMenuDisplaysEncoderAndUploadAdviceUsingTheRecording()
    {
        using var fixture = new MenuFixture();
        var obs = DataCatalog.Games().Single(game => game.Id == "obs");
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("Intel Core i9-14900K", "GenuineIntel", 24, 32, 3200),
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null)]
        };
        var hybridTopology = new CpuTopology([], new Dictionary<byte, long>(), CoreTopologies:
        [new CpuCoreTopology(0, 0, 0, 1), new CpuCoreTopology(0, 1, 1, 2)]);
        var app = fixture.Create([], [new InstalledGame(obs, Path.Combine(fixture.Directory, "obs64.exe"))], viewTools: new Tools(),
            cpuTopologyReader: () => hybridTopology);

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "4\nS\n0\n");
        Assert.Contains("NVENC AV1", output);
        Assert.Contains("Twitch", output);
        Assert.Contains("E-cores", output);
        LocalizedAssert.Contains("Dois PCs ou placa de captura", "Two PCs or capture card", output);
        Assert.Empty(fixture.Events);
    }

    private static void InstallPresentMonFixture(string folder)
    {
        var tools = Directory.CreateDirectory(Path.Combine(folder, "tools"));
        File.WriteAllText(Path.Combine(tools.FullName, PresentMonTool.FileName), "Fixture never launched");
    }

    internal sealed class Scheduler : IBootProtectionSystem
    {
        private readonly HashSet<string> _active = new(StringComparer.Ordinal);
        public List<string> Registered { get; } = [];
        public List<string> Removed { get; } = [];
        public bool IsRegistered(ScheduleDefinition schedule) => _active.Contains(schedule.Id);
        public void Register(ScheduleDefinition schedule) { _active.Add(schedule.Id); Registered.Add(schedule.Id); }
        public void Remove(ScheduleDefinition schedule) { _active.Remove(schedule.Id); Removed.Add(schedule.Id); }
        public IDisposable MountUser(string owner, IActionLog log) => throw new NotSupportedException();
        public AppServices ForUser(string directory, string owner, IActionLog log) => throw new NotSupportedException();
        public void Notify(string title, string message, IActionLog log) => throw new NotSupportedException();
    }

    private sealed class Tools : IViewTools
    {
        public IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> Presets { get; init; } = [];
        public List<string> Closed { get; } = [];
        public List<bool> CleanupCalls { get; } = [];
        public List<string> Captures { get; } = [];
        public int CaptureFailures { get; set; }
        public bool NvidiaAvailable { get; init; }
        public bool NvidiaProfilesAvailable => NvidiaAvailable;
        public double UploadSpeed { get; init; } = 12;
        public bool AmdProfilesAvailable(AppServices app) => false;
        public IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> GamePresets(IReadOnlyList<InstalledGame> games) => Presets;
        public double UploadMbps() => UploadSpeed;
        public IReadOnlyList<(string Name, long Memory)> Processes() => [("OneDrive", 1L << 30), ("audiodg", 1L << 20)];
        public void CloseProcesses(string name, IActionLog log) => Closed.Add(name);
        public IReadOnlyList<StartupEntry> StartupEntries() =>
            [new("Programa de teste", "OneDrive.exe", "Startup [teste]", RegistryHiveName.CurrentUser, @"SOFTWARE\Fixture", true)];
        public IReadOnlyList<CleanupResult> Clean(IReadOnlyList<CleanupTarget> targets, bool dryRun, IActionLog log)
        {
            CleanupCalls.Add(dryRun);
            return [new CleanupResult(new CleanupTarget("temporários de teste", "fixture", 2), 3, 1L << 30, dryRun ? 0 : 1)];
        }
        public IReadOnlyList<double> MouseTimestamps(TimeSpan duration) => Enumerable.Range(0, 100).Select(index => (double)index).ToArray();
        public IReadOnlyList<UsbPollingResult> UsbPolling() =>
            [new("Teclado fixture (1234:0001)", UsbDeviceKind.Keyboard, UsbSpeed.Full, 1000), new("Mouse fixture (1234:0002)", UsbDeviceKind.Mouse, UsbSpeed.High, 8000)];
        public QuickBenchResult QuickBench(string temporaryFolder) => new(100, 500, 20_000, 900);
        public KernelLatencyReport KernelLatency(TimeSpan duration, IActionLog log, CpuModelMatch? model, CpuTopology? topology,
            IReadOnlyList<GameDefinition> games)
        {
            var accumulator = new KernelLatencyAccumulator();
            accumulator.Add(new KernelEvent(KernelEventKind.ImageLoad, 1000, Size: 500, FileName: "fixture.sys"));
            accumulator.Add(new KernelEvent(KernelEventKind.Dpc, 1010, 1500));
            accumulator.Add(new KernelEvent(KernelEventKind.ImageLoad, 4000, Size: 500, FileName: "USBXHCI.SYS"));
            accumulator.Add(new KernelEvent(KernelEventKind.Isr, 4010, 90));
            accumulator.Add(new KernelEvent(KernelEventKind.ReadyThread, 0, ThreadId: 5, TimestampMicroseconds: 10));
            accumulator.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 5, Processor: 1, TimestampMicroseconds: 35));
            return accumulator.Build(duration);
        }
        public LatencySample Latency(TimeSpan duration) => new(2, 8, 1, 6, 20, 60, 1);
        public BenchmarkRun Capture(string tool, string exe, string game, string label, int seconds, AppServices app, double warmup = 0)
        {
            Captures.Add(FormattableString.Invariant($"{exe}:{label}:{warmup}"));
            if (CaptureFailures > 0)
            {
                CaptureFailures--;
                throw new IOException("fixture capture failed");
            }
            var times = Enumerable.Repeat(label.Contains("depois", StringComparison.Ordinal) ? 8d : 10d, 20).ToArray();
            return new BenchmarkRun(label, game, DateTimeOffset.UnixEpoch, FrameAnalysis.Compute(times), null, times);
        }
    }
}
