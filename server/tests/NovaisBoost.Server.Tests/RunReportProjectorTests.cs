using System.Text.Json;
using System.Text.Json.Serialization;
using NovaisBoost.Core;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Tests;

public sealed class RunReportProjectorTests
{
    private static readonly JsonSerializerOptions ReportOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    [Fact]
    public void ProjectsBetaSamplesAndTheAppJsonRepresentationWithoutPersistingPcNames()
    {
        var sampleDirectory = Path.Combine(AppContext.BaseDirectory, "Samples");
        var samples = Directory.GetFiles(sampleDirectory, "*.json");
        Assert.Equal(3, samples.Length);

        foreach (var samplePath in samples)
        {
            var sampleJson = File.ReadAllText(samplePath);
            var report = JsonSerializer.Deserialize<RunReport>(sampleJson, ReportOptions);
            Assert.NotNull(report);

            var appJson = RunReportJson.Serialize(report);
            var appGeneratedReport = JsonSerializer.Deserialize<RunReport>(appJson, ReportOptions);
            Assert.NotNull(appGeneratedReport);
            var installationId = appGeneratedReport.Identification.InstallationId!.Value;
            var projection = RunReportProjector.Project(Guid.NewGuid(), Guid.NewGuid(), installationId, appGeneratedReport);

            Assert.Equal(appGeneratedReport.Identification.StartedAt.ToUniversalTime(), projection.Run.StartedAt);
            Assert.Equal(appGeneratedReport.Identification.AppVersion, projection.Run.AppVersion);
            Assert.Equal(RunReportProjector.HardwareClass(appGeneratedReport.HardwareAndSystem.Cpu, appGeneratedReport.HardwareAndSystem.Gpus[0].Model),
                $"{projection.Run.CpuVendor}/{projection.Run.GpuVendor}");
            Assert.Equal(appGeneratedReport.Plan.Included.Count + appGeneratedReport.Plan.Excluded.Count, projection.Tweaks.Count);
            Assert.DoesNotContain("PcName", JsonSerializer.Serialize(projection));
            Assert.DoesNotContain(appGeneratedReport.Identification.PcName!, JsonSerializer.Serialize(projection));
            Assert.All(projection.Problems, problem => Assert.Equal(projection.Run.Id, problem.RunId));
            Assert.All(projection.Metrics, metric => Assert.Equal(projection.Run.Id, metric.RunId));
        }
    }

    [Fact]
    public void ProjectionIsRepeatableForTheSameIdentifiersAndReport()
    {
        var report = JsonSerializer.Deserialize<RunReport>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "alpha.json")), ReportOptions);
        Assert.NotNull(report);
        var runId = Guid.NewGuid();
        var reportId = Guid.NewGuid();
        var installationId = report.Identification.InstallationId!.Value;

        var first = RunReportProjector.Project(runId, reportId, installationId, report);
        var second = RunReportProjector.Project(runId, reportId, installationId, report);

        Assert.Equal(JsonSerializer.Serialize(first), JsonSerializer.Serialize(second));
    }

    [Fact]
    public void RequiresCallerAssignedIdentifiers()
    {
        var report = JsonSerializer.Deserialize<RunReport>(
            File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "alpha.json")), ReportOptions);
        Assert.NotNull(report);

        Assert.Throws<ArgumentException>(() => RunReportProjector.Project(Guid.Empty, Guid.NewGuid(), Guid.NewGuid(), report));
    }
}
