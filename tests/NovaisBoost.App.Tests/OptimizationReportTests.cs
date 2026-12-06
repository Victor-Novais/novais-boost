using System.Text.Json;

namespace NovaisBoost.App.Tests;

public sealed class OptimizationReportTests
{
    [Fact]
    public void PartFiveOptimizationJsonRemainsReadableWithoutASchemaVersion()
    {
        const string partFiveJson = """
            {
              "applied": true,
              "game": null,
              "guide": null,
              "before": { "score": 71, "findings": [] },
              "after": { "score": 75, "findings": [] },
              "requiresReboot": false,
              "plan": {
                "level": "competitive",
                "pending": [{ "id": "game-mode", "changes": [{ "target": "mode", "current": "0", "expected": "1" }] }],
                "skipped": []
              },
              "results": [{
                "id": "game-mode",
                "changes": [{ "target": "mode", "current": "0", "expected": "1" }],
                "error": null
              }],
              "verified": 1,
              "pendingVerification": [],
              "unreadableVerification": [],
              "performance": "benchmark-required",
              "backup": null
            }
            """;

        var report = OptimizationReport.Read(partFiveJson);

        Assert.Equal(OptimizationReport.PartFiveSchemaVersion, report.SchemaVersion);
        Assert.True(report.Applied);
        var result = Assert.Single(report.Results!);
        Assert.Equal("game-mode", result.Id);
        Assert.Null(result.Outcome);
        Assert.Equal(JsonValueKind.Array, result.Changes!.Value.ValueKind);
        Assert.Equal(1, report.Verified);
        Assert.Equal("competitive", report.Plan!.Value.GetProperty("level").GetString());
    }

    [Fact]
    public void ReaderRejectsAnUnsupportedFutureSchemaVersion()
    {
        const string json = """{"schemaVersion":3,"applied":false}""";

        Assert.Throws<JsonException>(() => OptimizationReport.Read(json));
    }
}
