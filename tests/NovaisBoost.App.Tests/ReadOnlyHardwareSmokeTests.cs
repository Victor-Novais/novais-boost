using NovaisBoost.App;
using NovaisBoost.Core;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ReadOnlyHardwareSmokeTests
{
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
                Assert.Contains("ajuste(s) já aplicados", terminal.Output);
                RepairView.Draw(RepairView.Scan(app));
                Assert.Contains("alteração", terminal.Output);
            }
            finally { AnsiConsole.Console = previous; }

            Assert.Null(app.Snapshots.GetActive());
            Assert.Empty(directory.EnumerateFileSystemInfos());
        }
        finally { directory.Delete(recursive: true); }
    }
}
