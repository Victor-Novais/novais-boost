using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using System.ComponentModel;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ReadOnlyHardwareSmokeTests
{
    [WindowsFact]
    public void VramBudgetReadersReleaseWindowsAdaptersAndAllowTheProviderToBeAbsent()
    {
        var source = new DxgiSource();
        try
        {
            var available = source.Start();
            var readings = source.Sample(DateTimeOffset.UnixEpoch).ToArray();
            Assert.Equal(available, readings.Length > 0);
            Assert.All(readings, reading =>
            {
                Assert.Equal("GP-14", reading.MetricId);
                Assert.Contains("DXGI", reading.Source, StringComparison.Ordinal);
                if (reading.Value is { } budget)
                    Assert.True(budget >= 0 && double.IsFinite(budget));
            });
        }
        finally
        {
            source.Stop();
        }
        Assert.Empty(source.Sample(DateTimeOffset.UnixEpoch));
    }

    [WindowsFact]
    public void UnsignedFilesAreRejectedByBothUpdateVerificationChecks()
    {
        using var fixture = new MenuFixture();
        var candidate = Path.Combine(fixture.Directory, "unsigned.exe");
        File.WriteAllText(candidate, "Fixture with no certificate or executable code");

        Assert.Null(WindowsUpdateSystem.Instance.Publisher(candidate));
        Assert.False(WindowsUpdateSystem.Instance.IsTrusted(candidate));
    }

    [WindowsFact]
    public void NativeCpuTopologyAndProcessReadersTolerateMissingHardware()
    {
        using var process = System.Diagnostics.Process.GetCurrentProcess();
        var runtime = new WindowsGuardianRuntime(new GuardianEnvironment(FormFactorPreference.Auto, new NullLog()));
        using var self = runtime.OpenProcess(process.Id);
        Assert.Equal(process.Id, self.Id);
        Assert.Equal(process.ProcessName, self.Name);
        Assert.True(self.CpuTime >= TimeSpan.Zero);
        Assert.True(self.WorkingSetBytes > 0);
        Assert.True(Enum.IsDefined(self.Priority));
        var snapshot = runtime.Processes().ToArray();
        try { Assert.Contains(snapshot, candidate => candidate.Id == process.Id); }
        finally { foreach (var candidate in snapshot) candidate.Dispose(); }

        var topology = CpuTopologyReader.TryRead();
        if (topology is not null)
        {
            Assert.NotEmpty(topology.Sets);
            Assert.Equal(topology.Sets.Count, topology.Sets.Select(set => set.Id).Distinct().Count());
            var identifiers = topology.Sets.Select(set => set.Id).ToHashSet();
            Assert.All(topology.BackgroundSets().Concat(topology.GameSets()), id => Assert.Contains(id, identifiers));
        }
        Assert.False(runtime.BackgroundSets().Intersect(runtime.GameSets()).Any());
        if (runtime.ReadVramPercent() is { } supported)
            Assert.InRange(supported, 0, 100);
    }

    [WindowsFact]
    public void HardwareCardAndNativeCommandOutputWorkWithoutAnAdministrator()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var card = HardwareCard.Read(new NullLog(), FormFactorPreference.Auto);
        var output = ConsoleReviewTests.Draw(_ => HardwareCard.Draw(card), app, "");
        Assert.Contains("Windows", output);
        var command = Path.Combine(Environment.SystemDirectory, "cmd.exe");
        Assert.Contains("f33-output-fixture", WindowsCommand.Run(command, "/d", "/c", "echo f33-output-fixture"));
        Assert.Equal(17, Assert.Throws<Win32Exception>(() => WindowsCommand.Run(command, "/d", "/c", "exit 17")).NativeErrorCode);
    }

    [WindowsFact]
    public void WindowsReadersProduceReportsWithoutCreatingABackup()
    {
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var log = new NullLog();
            var app = AppServices.Create(directory.FullName, log, "read-only-test");
            var doctor = Doctor.Evaluate(DoctorProbe.Capture(isAdmin: false, app), "test");
            Assert.Contains(doctor.Checks, check => check.Id == "presentmon");
            Assert.DoesNotContain(doctor.Checks, check => check.Id.Contains("PerfFormattedData", StringComparison.Ordinal));

            var pc = app.Pc;
            var diagnostic = DiagnosticView.Evaluate(pc, log);
            using var snapshot = CommandLineTests.Serialize(new { pc, report = diagnostic });
            Assert.NotEmpty(snapshot.RootElement.GetProperty("pc").GetProperty("os").GetProperty("build").GetString()!);
            Assert.InRange(diagnostic.Score, 0, 100);

            var ui = new ConsoleUi(app);
            using var preview = CommandLineTests.Serialize(ui.PreviewReport(TweakLevel.Competitive));
            Assert.Equal("competitive", preview.RootElement.GetProperty("level").GetString());
            Assert.True(preview.RootElement.TryGetProperty("pending", out _));

            var terminal = new TestConsole().Width(150);
            var previous = AnsiConsole.Console;
            AnsiConsole.Console = terminal;
            try
            {
                DoctorView.Draw(doctor);
                Assert.Contains(Strings.T("doctor.title"), terminal.Output);
                Assert.Contains("Win32_OperatingSystem", terminal.Output);
                ui.Preview(TweakLevel.Competitive);
                LocalizedAssert.Contains("ajuste(s) já aplicados", "adjustment(s) already applied", terminal.Output);
                var repairs = RepairView.Scan(app);
                RepairView.Draw(repairs);
                if (repairs.Found.Count == 0)
                    LocalizedAssert.Contains("Nenhuma alteração suspeita encontrada", "No suspicious changes found", terminal.Output);
                else
                    LocalizedAssert.Contains("alteração(ões) de outros otimizadores", "change(s) from other optimizers", terminal.Output);
            }
            finally { AnsiConsole.Console = previous; }

            Assert.Null(app.Snapshots.GetActive());
            Assert.Empty(directory.EnumerateFileSystemInfos());
        }
        finally { directory.Delete(recursive: true); }
    }
}
