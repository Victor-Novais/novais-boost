using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal enum ReadOnlyMode { Doctor, Diagnostic, Simulate, Repair, Metrics, Monitor, AnalyzeCsv, Laboratory, Optimize, Game, Input, Explain, ObsCost, ApplicationTest }

internal sealed record ReadOnlyRequest(ReadOnlyMode? Mode, bool Json, TweakLevel Level, string? ErrorKey);

internal static class ReadOnlyCommand
{
    private static readonly string[] OtherWriteModes = ["--aplicar", "--reverter-tudo", "--voltar-versao", "--desinstalar", "--guardian", "--tarefa", "--beta-convite", "--beta-status"];
    private static readonly (string Flag, ReadOnlyMode Mode)[] Modes =
    [
        ("--doctor", ReadOnlyMode.Doctor), ("--diagnostico", ReadOnlyMode.Diagnostic),
        ("--simular", ReadOnlyMode.Simulate), ("--reparar", ReadOnlyMode.Repair), ("--metricas", ReadOnlyMode.Metrics), ("--monitor", ReadOnlyMode.Monitor),
        ("--analisar-csv", ReadOnlyMode.AnalyzeCsv), ("--laboratorio", ReadOnlyMode.Laboratory), ("--obs-custo", ReadOnlyMode.ObsCost),
        ("--otimizar", ReadOnlyMode.Optimize), ("--jogo", ReadOnlyMode.Game), ("--entrada", ReadOnlyMode.Input), ("--explicar", ReadOnlyMode.Explain),
        ("--teste-aplicacao", ReadOnlyMode.ApplicationTest)
    ];

    /// <summary>Every read-only flag, for the manual test (F39.5).</summary>
    internal static IEnumerable<string> Flags => Modes.Where(mode => mode.Mode != ReadOnlyMode.ApplicationTest).Select(mode => mode.Flag);

    internal static ReadOnlyRequest Parse(string[] args)
    {
        var flags = args.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var json = flags.Contains("--json");
        var matches = Modes.Where(command => flags.Contains(command.Flag)).ToArray();
        if (matches.Any(command => command.Mode == ReadOnlyMode.Game))
            matches = matches.Where(command => command.Mode != ReadOnlyMode.Optimize).ToArray();
        var level = flags.Contains("--extremo") ? TweakLevel.Extreme : TweakLevel.Competitive;
        var error = json && matches.Length != 1 ? "cli.jsonUsage" : matches.Length > 1 ? "cli.readOnlyConflict" : null;
        var mode = matches.Length == 1 ? matches[0].Mode : (ReadOnlyMode?)null;
        if (mode is ReadOnlyMode.Optimize or ReadOnlyMode.Game && flags.Overlaps(OtherWriteModes))
            error = "cli.readOnlyConflict";
        if (mode == ReadOnlyMode.ApplicationTest && flags.Overlaps(OtherWriteModes))
            error = "cli.readOnlyConflict";
        if (mode is not null && flags.Contains("--beta-convite"))
            error = "cli.readOnlyConflict";
        if (mode == ReadOnlyMode.Game && ValueAfter(args, "--jogo") is null)
            error = "optimization.missingGame";
        return new(mode, json, level, error);
    }

    /// <summary>F35.10: the file after --analisar-csv, or null when it is missing.</summary>
    internal static string? CsvPath(string[] args) => ValueAfter(args, "--analisar-csv");

    internal static string? ValueAfter(string[] args, string option)
    {
        var index = Array.FindIndex(args, arg => arg.Equals(option, StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal) ? args[index + 1] : null;
    }

    /// <summary>Statistics of a PresentMon CSV, with the same formulas as the benchmark (no warm-up is skipped).</summary>
    internal static object CsvReport(string path, double stutterMinimumMs)
    {
        IReadOnlyList<FrameSample> frames;
        using (var reader = new StreamReader(path))
            frames = FrameAnalysis.ReadPresentMonFrames(reader);
        var stats = FrameAnalysis.Compute(frames, stutterMinimumMs);
        return new { file = Path.GetFileName(path), stats, insights = FrameInsightAnalysis.Compute(frames) };
    }

    /// <summary>F39.2: the id after --explicar, or null when none was given.</summary>
    internal static string? ExplainId(string[] args)
    {
        var index = Array.FindIndex(args, arg => arg.Equals("--explicar", StringComparison.OrdinalIgnoreCase));
        return index >= 0 && index + 1 < args.Length && !args[index + 1].StartsWith("--", StringComparison.Ordinal) ? args[index + 1] : null;
    }

    internal static void WriteJson<T>(TextWriter stdout, T report) => stdout.WriteLine(JsonSerializer.Serialize(report, ReportStore.Json));

    internal static object SimulationReport(TweakLevel level, SimulationScan scan, IReadOnlyDictionary<string, string> warnings,
        HardwareCoverage? coverage = null) => new
    {
        level,
        effectiveLevel = coverage?.Limit(level) ?? level,
        limitation = coverage?.BlockReason(level),
        scan.AlreadyApplied,
        alreadySet = scan.AlreadySet,
        pending = scan.Pending.Select(item => new
        {
            item.Tweak.Id, name = item.Tweak.DisplayName, item.Tweak.Evidence, item.Tweak.RequiresReboot, item.Changes,
            warning = warnings.GetValueOrDefault(item.Tweak.Id)
        }),
        excluded = scan.Excluded.Select(item => new
        {
            item.Tweak.Id,
            name = item.Tweak.DisplayName,
            status = item.Outcome.Status,
            reason = item.Outcome.Reason,
            error = item.Outcome.Error
        }),
        skipped = scan.Skipped.Select(item => new { item.Tweak.Id, name = item.Tweak.DisplayName, item.Reason })
    };

    internal static object RepairReport(RepairScan scan, CrashAfterAdjustmentSuggestion? suggestion = null,
        RunReportFileSet? runReportFiles = null) => new
    {
        found = scan.Found.Select(item => new { item.Repair.Id, name = item.Repair.DisplayName, description = item.Repair.DisplayDescription, item.Changes }),
        unreadable = scan.Unreadable.Select(item => new { item.Repair.Id, name = item.Repair.DisplayName, item.Reason }),
        suggestedRevert = suggestion is null ? null : new
        {
            category = suggestion.Category,
            tweakIds = suggestion.TweakIds,
            tweakNames = suggestion.TweakNames,
            suggestion.AppliedAt,
            suggestion.CrashAt,
            correlationOnly = true
        },
        runReportFiles
    };
}
