using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Versioned optimization report; an omitted version identifies the Part 5 format.</summary>
internal sealed record OptimizationReport
{
    public const int CurrentSchemaVersion = 2;
    public const int PartFiveSchemaVersion = 1;

    public int SchemaVersion { get; init; } = PartFiveSchemaVersion;
    public bool Applied { get; init; }
    public string? Game { get; init; }
    public JsonElement? Guide { get; init; }
    public JsonElement? Before { get; init; }
    public JsonElement? After { get; init; }
    public bool? RequiresReboot { get; init; }
    public JsonElement? Plan { get; init; }
    public OptimizationReportResult[]? Results { get; init; }
    public int? PlannedAdjustments { get; init; }
    public int? KnownResults { get; init; }
    public int? ResultsKnownPercent { get; init; }
    public bool? ExecutionComplete { get; init; }
    public string[]? MissingResults { get; init; }
    public int? Verified { get; init; }
    public JsonElement? PendingVerification { get; init; }
    public JsonElement? UnreadableVerification { get; init; }
    public string? Performance { get; init; }
    public JsonElement? Backup { get; init; }
    public RunReportFileSet? RunReportFiles { get; init; }

    public static OptimizationReport Read(string json)
    {
        var report = JsonSerializer.Deserialize<OptimizationReport>(json, ReportStore.Json)
            ?? throw new JsonException("Optimization report is empty.");
        if (report.SchemaVersion is < PartFiveSchemaVersion or > CurrentSchemaVersion)
            throw new JsonException($"Unsupported optimization report schema version: {report.SchemaVersion}.");
        return report;
    }
}

internal sealed record OptimizationReportResult
{
    public string Id { get; init; } = "";
    public JsonElement? Changes { get; init; }
    public string? Error { get; init; }
    public TweakOutcome? Outcome { get; init; }
}
