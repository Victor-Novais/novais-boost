using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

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

            using var preview = CommandLineTests.Serialize(new ConsoleUi(app).PreviewReport(TweakLevel.Competitive));
            Assert.Equal("competitive", preview.RootElement.GetProperty("level").GetString());
            Assert.True(preview.RootElement.TryGetProperty("pending", out _));
            Assert.Null(app.Snapshots.GetActive());
            Assert.Empty(directory.EnumerateFileSystemInfos());
        }
        finally { directory.Delete(recursive: true); }
    }
}
