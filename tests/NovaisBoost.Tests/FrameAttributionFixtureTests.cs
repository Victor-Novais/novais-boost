using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class FrameAttributionFixtureTests
{
    private sealed record Fixture(string Id, string Kind, double FrameMs, string? Process, double CpuPercent,
        double? IoBytesPerSecond, int Stutters, int StuttersNearSpike, int Spikes, double LossPercent,
        string? ExpectedCause, string? ExpectedFinding);

    [Fact]
    public void FixtureAttributesAtLeastEightyPercentOfFrameSpikes()
    {
        var root = FindRoot();
        var fixtures = JsonSerializer.Deserialize<Fixture[]>(File.ReadAllText(Path.Combine(root, "tests", "NovaisBoost.Tests", "Fixtures", "frame-attribution.json")),
            JsonSerializerOptions.Web)!;
        var attributed = 0;

        foreach (var fixture in fixtures)
        {
            string? actualCause;
            string? actualFinding = null;
            if (fixture.Kind == "process")
            {
                var activity = fixture.Process is null
                    ? Array.Empty<ProcessActivitySample>()
                    : [new ProcessActivitySample(fixture.FrameMs / 1000, fixture.Process, fixture.CpuPercent, fixture.IoBytesPerSecond)];
                var match = Assert.Single(FrameAttribution.Match([new FrameSample(fixture.FrameMs)], activity, thresholdMs: 30));
                actualCause = match.Process is null ? null : "process";
            }
            else
            {
                var network = new NetworkDuringCapture(10, 20, 2, fixture.LossPercent, 45,
                    fixture.Spikes, fixture.Stutters, fixture.StuttersNearSpike);
                var finding = Assert.Single(CaptureNetwork.Evaluate(network).ToArray());
                actualFinding = finding.Id;
                actualCause = "network";
            }

            Assert.Equal(fixture.ExpectedCause, actualCause);
            Assert.Equal(fixture.ExpectedFinding, actualFinding);
            if (actualCause is not null)
                attributed++;
        }

        Assert.Equal(5, fixtures.Length);
        Assert.True(attributed >= Math.Ceiling(fixtures.Length * 0.8), $"Only {attributed}/{fixtures.Length} frame-spike fixtures had an attributable cause.");
    }

    private static string FindRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }
}
