using System.Globalization;
using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ProgramFlowTests
{
    [Fact]
    public void AdminMenuShowsTheHardwareSummaryAndExitsWithoutMakingChanges()
    {
        using var fixture = new MenuFixture();
        new AppSettings(TermsAccepted: Terms.Version, Updates: new UpdateSettings(Check: false), GuidedSetupDone: true).Save(fixture.Directory);
        fixture.Hardware = fixture.Hardware with
        {
            Memory = new MemoryInfo(16L << 30, 8L << 30, []),
            Cpu = new CpuInfo("Fixture CPU [literal]", "fixture", 4, 8, 3200),
            Gpus = [new GpuInfo("Fixture GPU", null, null, null, null)]
        };
        var host = new Host(fixture.Create([])) { Admin = true };
        var output = InvokeWithInput(host, "0\n", []);
        Assert.Equal(0, output.Code);
        Assert.Contains(Strings.T("hardwareCard.title"), output.Screen);
        Assert.Contains("Fixture CPU [literal]", output.Screen);
        Assert.Contains("Fixture GPU", output.Screen);
        Assert.Contains("16 GiB", output.Screen);
        Assert.Empty(fixture.Events);
        Assert.Null(host.App.Snapshots.GetActive());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void OptimizePreviewsOnlyRecommendedProvenChangesWithoutBackup(bool admin)
    {
        using var fixture = new MenuFixture();
        var recommended = MenuFixture.Tweak("game-mode", "Game Mode");
        var custom = MenuFixture.Tweak("custom", "Custom") with { Evidence = TweakEvidence.Experimental };
        var host = new Host(fixture.Create([recommended, custom])) { Admin = admin };
        var output = Invoke(host, "--otimizar", "--json");

        Assert.Equal(0, output.Code);
        using var report = JsonDocument.Parse(output.Json);
        Assert.Equal(OptimizationReport.CurrentSchemaVersion, report.RootElement.GetProperty("schemaVersion").GetInt32());
        Assert.False(report.RootElement.GetProperty("applied").GetBoolean());
        Assert.False(report.RootElement.GetProperty("executionComplete").GetBoolean());
        Assert.Equal(0, report.RootElement.GetProperty("resultsKnownPercent").GetInt32());
        Assert.Equal("game-mode", report.RootElement.GetProperty("missingResults")[0].GetString());
        Assert.Equal("game-mode", report.RootElement.GetProperty("plan").GetProperty("pending")[0].GetProperty("id").GetString());
        Assert.Empty(fixture.Events);
        Assert.Equal(0, host.OpenCalls);
        Assert.Equal(0, host.ElevationRequests);
    }

    [Fact]
    public void ConfirmedOptimizationCreatesTheBackupAndVerifiesTheFakeWrite()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("game-mode", "Game Mode")]);
        var host = new Host(app);
        Invoke(host, "--otimizar", "--confirmar");
        Assert.Equal(1, host.ElevationRequests);
        Assert.Empty(fixture.Events);

        host.Admin = true;
        var output = Invoke(host, "--otimizar", "--confirmar", "--json");
        Assert.Equal(0, output.Code);
        using var report = JsonDocument.Parse(output.Json);
        var document = report.RootElement.GetProperty("report");
        Assert.Equal(OptimizationReport.CurrentSchemaVersion, document.GetProperty("schemaVersion").GetInt32());
        Assert.Equal(1, document.GetProperty("verified").GetInt32());
        Assert.Equal("appliedVerified", document.GetProperty("results")[0].GetProperty("outcome").GetProperty("status").GetString());
        Assert.Equal(1, document.GetProperty("plannedAdjustments").GetInt32());
        Assert.Equal(1, document.GetProperty("knownResults").GetInt32());
        Assert.Equal(100, document.GetProperty("resultsKnownPercent").GetInt32());
        Assert.True(document.GetProperty("executionComplete").GetBoolean());
        Assert.Empty(document.GetProperty("missingResults").EnumerateArray());
        Assert.Equal("benchmark-required", document.GetProperty("performance").GetString());
        Assert.True(File.Exists(report.RootElement.GetProperty("path").GetString()));
        Assert.Equal(["restore-point", "write:game-mode"], fixture.Events);
        Assert.NotNull(app.Snapshots.GetActive());
    }

    [Fact]
    public void OptimizationRecordsRebootAndDefersTheAfterDiagnosis()
    {
        using var fixture = new MenuFixture();
        var scheduler = new ViewFlowTests.Scheduler();
        var tweak = MenuFixture.Tweak("game-mode", "Game Mode") with { RequiresReboot = true };
        var host = new Host(fixture.Create([tweak], bootSystem: scheduler)) { Admin = true };
        var output = Invoke(host, "--otimizar", "--confirmar", "--json");

        Assert.Equal(0, output.Code);
        using var json = JsonDocument.Parse(output.Json);
        var report = json.RootElement.GetProperty("report");
        Assert.True(report.GetProperty("requiresReboot").GetBoolean());
        Assert.Equal(JsonValueKind.Null, report.GetProperty("after").ValueKind);
        Assert.Contains(Schedules.BootGuard.Id, scheduler.Registered);
        Assert.Equal(["restore-point", "write:game-mode"], fixture.Events);
    }

    [Fact]
    public void OptimizationPreviewShowsPendingChangesAndReasonsForSkippedItems()
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("AMD Ryzen 7 7800X3D", "AuthenticAMD", 8, 16, 4200),
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null, PciId: new(0x10DE, 0x2786))]
        };
        var pending = MenuFixture.Tweak("game-mode", "Game Mode");
        var skipped = MenuFixture.Tweak("power-plan", "Power plan");
        var app = fixture.Create([pending, skipped], optimizationPolicy: tweak => tweak.Id == skipped.Id ? "fixture policy" : null);

        var screen = Invoke(new Host(app), "--otimizar").Screen;

        Assert.Contains("Game Mode", screen);
        Assert.Contains(Strings.T("optimization.excluded", "Power plan", Strings.T("tweakOutcome.reason.hardware")), screen);
        Assert.Empty(fixture.Events);
    }

    [Theory]
    [InlineData("--jogo", "valorant", 0)]
    [InlineData("--jogo", "invalid", 2)]
    [InlineData("--jogo", "--otimizar", 2)]
    [InlineData("--otimizar", "--aplicar", 2)]
    public void GameGuidesAndConflictingCommandsNeverWriteWindows(string mode, string arg, int expected)
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([]));
        var output = Invoke(host, mode, arg, "--json");
        Assert.Equal(expected, output.Code);
        using var report = JsonDocument.Parse(output.Json);
        if (expected == 0)
            Assert.Contains("playvalorant.com", report.RootElement.GetProperty("guide").GetProperty("source").GetString());
        Assert.Empty(fixture.Events);
        Assert.Equal(0, host.OpenCalls);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ReadOnlyModesUseTheCorrectHistoryDirectoryAndNeverRequestElevation(bool admin)
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([MenuFixture.Tweak("safe", "Ajuste de teste")])) { Admin = admin };
        var (exitCode, output, _) = Invoke(host, "--doctor", "--json");
        Assert.Equal(0, exitCode);
        using var doctor = JsonDocument.Parse(output);
        Assert.Contains(doctor.RootElement.GetProperty("checks").EnumerateArray(), item =>
            item.GetProperty("id").GetString() == "presentmon" && item.GetProperty("status").GetString() == "green");
        Assert.Equal(0, host.OpenCalls);
        Assert.Equal(admin, host.DoctorWasAdmin);

        var first = Invoke(host, "--diagnostico", "--json");
        var second = Invoke(host, "--diagnostico", "--json");
        Assert.Equal(0, first.Code);
        Assert.Equal(0, second.Code);
        using var initialDoc = JsonDocument.Parse(first.Json);
        using var repeatDoc = JsonDocument.Parse(second.Json);
        Assert.Equal(JsonValueKind.Null, initialDoc.RootElement.GetProperty("report").GetProperty("changes").ValueKind);
        var problemReport = initialDoc.RootElement.GetProperty("problemsFound");
        Assert.Equal(Strings.T("problems.title"), problemReport.GetProperty("title").GetString());
        Assert.Equal(initialDoc.RootElement.GetProperty("report").GetProperty("findings").GetArrayLength(),
            problemReport.GetProperty("items").GetArrayLength());
        Assert.All(problemReport.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.Equal("notMeasured", item.GetProperty("gainStatus").GetString());
            Assert.Equal(JsonValueKind.Null, item.GetProperty("measuredChangePercent").ValueKind);
            Assert.False(string.IsNullOrWhiteSpace(item.GetProperty("action").GetString()));
        });
        var telemetry = initialDoc.RootElement.GetProperty("telemetry").EnumerateArray().ToArray();
        Assert.Contains(telemetry, row => row.GetProperty("id").GetString() == "SY-01" &&
            !string.IsNullOrWhiteSpace(row.GetProperty("source").GetString()));
        Assert.Equal(0, repeatDoc.RootElement.GetProperty("report").GetProperty("changes").GetProperty("scoreDelta").GetInt32());
        var history = Path.Combine(admin ? Path.Combine(fixture.Directory, "reports") : host.UserReportsDirectory, "history.jsonl");
        Assert.Equal(2, File.ReadAllLines(history).Length);
        Assert.Equal(admin ? 2 : 0, host.OpenCalls);
        Assert.Equal(0, host.ElevationRequests);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void SimulationAndRepairProduceBothJsonAndTerminalOutputUsingTheSamePreview()
    {
        using var fixture = new MenuFixture();
        fixture.Values["FeatureSettingsOverride"] = RegistryValue.From(RegistryValueType.Dword, 3);
        var high = MenuFixture.Tweak("high", "Ajuste de nível 2") with { Level = TweakLevel.Competitive };
        var host = new Host(fixture.Create([MenuFixture.Tweak("safe", "Ajuste [teste]"), high]));

        var simulation = Invoke(host, "--simular", "--extremo", "--json");
        Assert.Equal(0, simulation.Code);
        using var simulated = JsonDocument.Parse(simulation.Json);
        Assert.Equal("extreme", simulated.RootElement.GetProperty("level").GetString());
        Assert.Equal("safe", simulated.RootElement.GetProperty("effectiveLevel").GetString());
        Assert.Equal("safe", Assert.Single(simulated.RootElement.GetProperty("pending").EnumerateArray()).GetProperty("id").GetString());
        Assert.Contains("--doctor --json", simulated.RootElement.GetProperty("limitation").GetString(), StringComparison.Ordinal);
        Assert.Contains("Ajuste [teste]", Invoke(host, "--simular").Screen);

        var repair = Invoke(host, "--reparar", "--json");
        Assert.Equal(0, repair.Code);
        using var repairs = JsonDocument.Parse(repair.Json);
        Assert.Contains(repairs.RootElement.GetProperty("found").EnumerateArray(), item => item.GetProperty("id").GetString() == "repair-cpu-mitigations");
        LocalizedAssert.Contains("Somente leitura", "Read-only", Invoke(host, "--reparar").Screen);
        Assert.Empty(fixture.Events);
        Assert.Equal(0, host.OpenCalls);
    }

    [Fact]
    public void UnknownHardwareKeepsDiagnosisAndBlocksAdvancedDirectApplicationBeforeBackup()
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("Intel(R) Core(TM) i7-12700K", "GenuineIntel", 12, 20, 4900),
            Gpus = [new GpuInfo("Future Radeon", null, null, null, null, PciId: new(0x1002, 0xFFFF))]
        };
        var tweak = MenuFixture.Tweak("high", "Ajuste de nível 2") with { Level = TweakLevel.Competitive };
        var app = fixture.Create([tweak], optimizationPolicy: item => fixture.Hardware.Coverage.BlockReason(item.Level));
        var host = new Host(app);
        var result = Invoke(host, "--diagnostico", "--json");
        Assert.Equal(0, result.Code);
        using var diagnostic = JsonDocument.Parse(result.Json);
        var pc = diagnostic.RootElement.GetProperty("pc");
        var coverage = pc.GetProperty("coverage");
        Assert.True(coverage.GetProperty("cpuClassified").GetBoolean());
        Assert.False(coverage.GetProperty("graphicsClassified").GetBoolean());
        Assert.Equal("--doctor --json", coverage.GetProperty("profileReportCommand").GetString());
        Assert.Equal("Intel Core i7-12700K", pc.GetProperty("cpu").GetProperty("classification").GetProperty("model").GetString());
        // Wide console: the pt-BR message is longer than 140 columns and would wrap between "--doctor" and "--json".
        Assert.Contains("--doctor --json", ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n0\n0\n", width: 240));

        Assert.Throws<InvalidOperationException>(() => app.Engine.Apply(tweak, dryRun: false));
        Assert.Empty(fixture.Events);
        Assert.Null(app.Snapshots.GetActive());
    }

    [Fact]
    public void KnownHardwareKeepsCompetitivePreviewAndShowsTheClassificationSource()
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Cpu = new CpuInfo("AMD Ryzen 5 7600X", "AuthenticAMD", 6, 12, 4700),
            Gpus = [new GpuInfo("NVIDIA GeForce RTX 4070", null, null, null, null, PciId: new(0x10DE, 0x2786))]
        };
        var tweak = MenuFixture.Tweak("competitive", "Ajuste de nível 2") with { Level = TweakLevel.Competitive };
        var host = new Host(fixture.Create([tweak]));
        using var simulation = JsonDocument.Parse(Invoke(host, "--simular", "--json").Json);
        Assert.Equal("competitive", simulation.RootElement.GetProperty("effectiveLevel").GetString());
        Assert.Equal("competitive", Assert.Single(simulation.RootElement.GetProperty("pending").EnumerateArray()).GetProperty("id").GetString());
        var output = Invoke(host, "--diagnostico").Screen;
        Assert.Contains("Ryzen 7000 / Zen 4", output, StringComparison.Ordinal);
        Assert.Contains("2786", output, StringComparison.Ordinal);
        Assert.Contains("download.nvidia.com", output, StringComparison.Ordinal);
        LocalizedAssert.Contains("Problemas encontrados", "Problems found", output);
        LocalizedAssert.Contains("Ganho não medido neste PC", "Gain not measured on this PC", output);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void InputCommandIsReadOnlyAndReturnsJsonWithFindings()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([], configure: runtime => runtime with
        {
            UsbTopology = new EmptyInputTopology(),
            InputSettings = new EmptyInputSettings()
        }));
        var json = Invoke(host, "--entrada", "--json");
        Assert.Equal(0, json.Code);
        using (var document = JsonDocument.Parse(json.Json))
        {
            Assert.True(document.RootElement.TryGetProperty("polling", out _));
            Assert.True(document.RootElement.TryGetProperty("findings", out _));
        }
        Assert.Contains(Strings.T("input.title"), Invoke(host, "--entrada").Screen);
        Assert.Equal(0, host.OpenCalls);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void ProgramRunUsesInjectedLanguageAndRestoresTheCallersLanguage()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([], configure: runtime => runtime with
        {
            UsbTopology = new EmptyInputTopology(),
            InputSettings = new EmptyInputSettings()
        }));
        var previousLanguage = Strings.Language;
        try
        {
            Strings.Use(Strings.English);
            var result = Invoke(host, "--entrada");
            Assert.Contains(Strings.In(Strings.English, "input.title"), result.Screen, StringComparison.Ordinal);
            Assert.Equal(Strings.English, Strings.Language);
        }
        finally
        {
            Strings.Use(previousLanguage);
        }
    }

    [Fact]
    public void MetricsAndMonitorCommandsAreReadOnlyAndValidateTheirOptions()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([]));
        var metrics = Invoke(host, "--metricas", "--json");
        Assert.Equal(0, metrics.Code);
        using (var json = JsonDocument.Parse(metrics.Json))
            Assert.Equal(162, json.RootElement.GetProperty("coverage").GetProperty("total").GetInt32());
        Assert.Contains("FR-01", Invoke(host, "--metricas").Screen);

        var monitorJson = Invoke(host, "--monitor", "--json");
        Assert.Equal(2, monitorJson.Code);
        using (var error = JsonDocument.Parse(monitorJson.Json))
            Assert.Equal(Strings.T("monitor.noJson"), error.RootElement.GetProperty("error").GetString());
        Assert.Equal(2, Invoke(host, "--monitor", "--segundos", "0").Code);
        Assert.Equal(2, Invoke(host, "--monitor", "--csv").Code);
        Assert.Equal(0, host.OpenCalls);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void LaboratoryCommandRunsThroughTheReadOnlyProgramRoute()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([]));

        var result = Invoke(host, "--laboratorio", "cs2-demo", "--grupo", "CPU", "--rodadas", "5", "--json");

        Assert.Equal(0, result.Code);
        using var report = JsonDocument.Parse(result.Json);
        Assert.Equal("cs2-demo", report.RootElement.GetProperty("id").GetString());
        Assert.Equal("CPU", report.RootElement.GetProperty("group").GetString());
        Assert.Equal(1, host.IdentityCalls);
        Assert.Equal(0, host.OpenCalls);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void AnalyzeCsvReportsStatsAndInsightsAndRejectsMissingFiles()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([]));
        var csv = Path.Combine(fixture.Directory, "captura.csv");
        File.WriteAllLines(csv, ["Application,MsBetweenPresents,MsCPUBusy,MsGPULatency,MsGPUTime,MsUntilDisplayed",
            .. Enumerable.Range(0, 60).Select(index => $"game.exe,{(index % 20 == 19 ? 25 : 8)},3,4,5,{(index % 30 == 0 ? "NA" : "6")}")]);
        var json = Invoke(host, "--analisar-csv", csv, "--json");
        Assert.Equal(0, json.Code);
        using (var document = JsonDocument.Parse(json.Json))
        {
            Assert.Equal(60, document.RootElement.GetProperty("stats").GetProperty("frames").GetInt32());
            Assert.Equal(2, document.RootElement.GetProperty("insights").GetProperty("droppedFrames").GetInt32());
            Assert.Equal("captura.csv", document.RootElement.GetProperty("file").GetString());
        }
        Assert.Contains("captura.csv", Invoke(host, "--analisar-csv", csv).Screen);
        var missing = Invoke(host, "--analisar-csv", Path.Combine(fixture.Directory, "nao-existe.csv"), "--json");
        Assert.Equal(2, missing.Code);
        Assert.Equal(2, Invoke(host, "--analisar-csv", "--json").Code);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void CliReturnsStructuredErrorsForUnsupportedWindowsAndFailedReaders()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([])) { Supported = false };
        var unsupported = Invoke(host, "--diagnostico", "--json");
        Assert.Equal(1, unsupported.Code);
        using var error = JsonDocument.Parse(unsupported.Json);
        Assert.Equal(Strings.T("cli.windowsRequired"), error.RootElement.GetProperty("error").GetString());
        Assert.Equal(0, host.IdentityCalls);
        host.Supported = true;
        host.DoctorFailure = new IOException("fixture provider failure");
        var doctor = Invoke(host, "--doctor", "--json");
        Assert.Equal(1, doctor.Code);
        using var doctorError = JsonDocument.Parse(doctor.Json);
        Assert.Equal("fixture provider failure", doctorError.RootElement.GetProperty("error").GetString());
    }

    [Fact]
    public void ApplicationTestRefusesPhysicalHostsBeforeIdentityElevationOrServiceCreation()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([]));

        var output = Invoke(host, "--teste-aplicacao", "--confirmar");

        Assert.Equal(1, output.Code);
        Assert.Contains(Strings.T("applicationTest.vmOnly"), output.Screen, StringComparison.Ordinal);
        Assert.Equal(0, host.IdentityCalls);
        Assert.Equal(0, host.ElevationRequests);
        Assert.Equal(0, host.OpenCalls);
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void ApplicationTestOnVmDefaultsToPreviewAndStillDoesNotWrite()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("application-test", "Application test");
        var host = new Host(fixture.Create([tweak])) { IsVirtualMachine = true };

        var preview = Invoke(host, "--teste-aplicacao");
        Assert.Equal(0, preview.Code);
        Assert.Contains(Strings.T("applicationTest.preview"), preview.Screen, StringComparison.Ordinal);
        Assert.Empty(fixture.Events);
        Assert.Equal(0, host.IdentityCalls);

        var elevation = Invoke(host, "--teste-aplicacao", "--confirmar");
        Assert.Equal(19, elevation.Code);
        Assert.Equal(1, host.ElevationRequests);
        Assert.Empty(fixture.Events);

        host.Admin = true;
        var confirmed = Invoke(host, "--teste-aplicacao", "--confirmar", "--json");
        Assert.Equal(0, confirmed.Code);
        using var report = JsonDocument.Parse(confirmed.Json);
        var applicationTest = report.RootElement.GetProperty("report").GetProperty("applicationTest");
        Assert.Equal(1, applicationTest.GetProperty("catalogAdjustments").GetInt32());
        Assert.Equal(1, applicationTest.GetProperty("individualResultsKnown").GetInt32());
        Assert.Equal(1, applicationTest.GetProperty("individuallyRevertedClean").GetInt32());
        Assert.All(applicationTest.GetProperty("results").EnumerateArray(), row =>
        {
            Assert.True(row.GetProperty("backupCreated").GetBoolean());
            Assert.True(row.GetProperty("readVerified").GetBoolean());
            Assert.True(row.GetProperty("revertedClean").GetBoolean());
        });
        Assert.True(File.Exists(report.RootElement.GetProperty("files").GetProperty("json").GetString()));
        Assert.DoesNotContain("application-test", fixture.Values.Keys);
        Assert.Null(host.App.Snapshots.GetActive());
    }

    [Theory]
    [InlineData(26200, null, true)]
    [InlineData(19045, null, false)]
    [InlineData(19045, "Diagnostic", true)]
    [InlineData(19045, "Simulate", true)]
    [InlineData(19045, "Laboratory", false)]
    [InlineData(19045, "ObsCost", true)]
    [InlineData(19045, "ApplicationTest", false)]
    [InlineData(18363, "Diagnostic", false)]
    [InlineData(18363, "Doctor", true)]
    public void Windows10LastReleaseRunsOnlyModesThatNeverChangeTheSystem(int build, string? mode, bool allowed) =>
        Assert.Equal(allowed, Program.Allows(mode is null ? null : Enum.Parse<ReadOnlyMode>(mode), build));

    [Fact]
    public void Windows10ReadOnlyModeShowsTheEndOfSupportNoticeButJsonStaysClean()
    {
        using var fixture = new MenuFixture();
        var host = new Host(fixture.Create([])) { WindowsBuild = 19045 };
        var screen = Invoke(host, "--metricas").Screen;
        Assert.Contains("Windows 10:", screen, StringComparison.Ordinal);
        var json = Invoke(host, "--metricas", "--json");
        Assert.Equal(0, json.Code);
        Assert.DoesNotContain("Windows 10", json.Json, StringComparison.Ordinal);
        host.WindowsBuild = 26200;
        Assert.DoesNotContain("Windows 10:", Invoke(host, "--metricas").Screen, StringComparison.Ordinal);
    }

    [Fact]
    public void CommandsRequireAdminAndExplicitConfirmationBeforeTheyReachTheFakeRegistry()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("safe", "Ajuste de teste")]);
        var host = new Host(app);

        Assert.Equal(19, Invoke(host, "--aplicar", "1", "--confirmar").Code);
        Assert.Equal(1, Invoke(host, "--guardian").Code);
        Assert.Equal(1, host.ElevationRequests);
        Assert.Equal(0, host.OpenCalls);
        host.Admin = true;
        Assert.Equal(2, Invoke(host, "--aplicar", "1").Code);
        Assert.Equal(2, Invoke(host, "--aplicar", "9", "--confirmar").Code);
        Assert.Empty(fixture.Events);

        Assert.Equal(0, Invoke(host, "--aplicar", "1", "--confirmar").Code);
        Assert.Equal(1, fixture.Values["safe"].Value.GetInt32());
        Assert.NotNull(app.Snapshots.GetActive());
        Assert.Equal(0, Invoke(host, "--reverter-tudo", "--confirmar").Code);
        Assert.Equal(["restore-point", "write:safe", "restore-point", "write:safe"], fixture.Events);
        Assert.Empty(fixture.Values);
        Assert.Null(app.Snapshots.GetActive());

        Assert.Equal(0, Invoke(host, "--tarefa", "protecao-boot").Code);
        Assert.Equal(1, Invoke(host, "--tarefa", "desconhecida").Code);
        Assert.Equal(1, Invoke(host, "--tarefa").Code);
    }

    private static (int Code, string Json, string Screen) Invoke(Host host, params string[] args) => InvokeWithInput(host, "", args);

    private static (int Code, string Json, string Screen) InvokeWithInput(Host host, string input, string[] args)
    {
        var oldOut = Console.Out;
        var oldEncoding = Console.OutputEncoding;
        var oldLanguage = Strings.Language;
        using var output = new StringWriter(CultureInfo.InvariantCulture);
        Console.SetOut(output);
        try
        {
            var code = -1;
            var screen = ConsoleReviewTests.Draw(_ => code = Program.Run(args, host, Strings.Language), host.App, input);
            return (code, output.ToString(), screen);
        }
        finally
        {
            Console.OutputEncoding = oldEncoding;
            Console.SetOut(oldOut);
            Strings.Use(oldLanguage);
        }
    }

    private sealed class Host(AppServices app) : IProgramHost
    {
        public AppServices App => app;
        public string DefaultDirectory => app.DataDirectory;
        public string PreviewDirectory => Path.Combine(app.DataDirectory, "preview");
        public string UserReportsDirectory => Path.Combine(app.DataDirectory, "user-reports");
        public bool Admin { get; set; }
        public bool Supported { get; set; } = true;
        public bool IsVirtualMachine { get; set; }
        public int WindowsBuild { get; set; } = 26200;
        public Exception? DoctorFailure { get; set; }
        public bool? DoctorWasAdmin { get; private set; }
        public int IdentityCalls { get; private set; }
        public int OpenCalls { get; private set; }
        public int ElevationRequests { get; private set; }
        public bool Supports(ReadOnlyMode? mode) => Supported;
        public bool IsSupportedVirtualMachine => IsVirtualMachine;
        public (bool Admin, string Owner) Account() { IdentityCalls++; return (Admin, app.Owner); }
        public string OpenDirectory() { OpenCalls++; return app.DataDirectory; }
        public AppServices CreateServices(string directory, IActionLog log, string owner, string? hardwareSettingsDirectory = null) => app;
        public int RequestElevation(string[] args) { ElevationRequests++; return 19; }

        public DoctorInput ReadDoctor(bool isAdmin, AppServices services)
        {
            DoctorWasAdmin = isAdmin;
            if (DoctorFailure is not null)
                throw DoctorFailure;
            return new DoctorInput(new DoctorWindows("Windows de teste", "25H2", "Fixture", 26200, 1),
                "X64", isAdmin, [], false, false, null, null, null, PresentMonTool.Sha256, true, [], [], false, false, []);
        }
    }

    private sealed class EmptyInputTopology : IUsbTopology
    {
        public IReadOnlyList<UsbInputDevice> InputDevices() => [];
        public byte[]? Connection(string hubPath, int port) => null;
    }

    private sealed class EmptyInputSettings : IInputSettings
    {
        public MouseAccelerationState? ReadMouse() => null;
    }
}
