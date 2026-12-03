using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal enum ReadOnlyMode { Doctor, Diagnostic, Simulate, Repair, Metrics, Monitor }

internal sealed record ReadOnlyRequest(ReadOnlyMode? Mode, bool Json, TweakLevel Level, string? ErrorKey);

internal static class ReadOnlyCommand
{
    private static readonly (string Flag, ReadOnlyMode Mode)[] Modes =
    [
        ("--doctor", ReadOnlyMode.Doctor), ("--diagnostico", ReadOnlyMode.Diagnostic),
        ("--simular", ReadOnlyMode.Simulate), ("--reparar", ReadOnlyMode.Repair), ("--metricas", ReadOnlyMode.Metrics), ("--monitor", ReadOnlyMode.Monitor)
    ];

    internal static ReadOnlyRequest Parse(string[] args)
    {
        var flags = args.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var json = flags.Contains("--json");
        var matches = Modes.Where(command => flags.Contains(command.Flag)).ToArray();
        var level = flags.Contains("--extremo") ? TweakLevel.Extreme : TweakLevel.Competitive;
        var error = json && matches.Length != 1 ? "cli.jsonUsage" : matches.Length > 1 ? "cli.readOnlyConflict" : null;
        return new(matches.Length == 1 ? matches[0].Mode : null, json, level, error);
    }

    internal static void WriteJson<T>(TextWriter stdout, T report) => stdout.WriteLine(JsonSerializer.Serialize(report, ReportStore.Json));

    internal static object SimulationReport(TweakLevel level, SimulationScan scan, IReadOnlyDictionary<string, string> warnings) => new
    {
        level,
        scan.AlreadyApplied,
        pending = scan.Pending.Select(item => new
        {
            item.Tweak.Id, item.Tweak.Name, item.Tweak.Evidence, item.Tweak.RequiresReboot, item.Changes,
            warning = warnings.GetValueOrDefault(item.Tweak.Id)
        }),
        skipped = scan.Skipped.Select(item => new { item.Tweak.Id, item.Tweak.Name, item.Reason })
    };

    internal static object RepairReport(RepairScan scan) => new
    {
        found = scan.Found.Select(item => new { item.Repair.Id, item.Repair.Name, item.Repair.Description, item.Changes }),
        unreadable = scan.Unreadable.Select(item => new { item.Repair.Id, item.Repair.Name, item.Reason })
    };
}
