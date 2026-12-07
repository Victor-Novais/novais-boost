using NovaisBoost.Core;
using Spectre.Console;
using System.Diagnostics;

namespace NovaisBoost.App;

internal sealed record RepairScan(
    IReadOnlyList<(TweakDefinition Repair, IReadOnlyList<SettingChange> Changes)> Found,
    IReadOnlyList<(TweakDefinition Repair, string Reason)> Unreadable);

/// <summary>
/// [10] Modo Reparar: read-only scan for damage left by other optimizers, then the normal review flow
/// (simulation → restore point → backup → restore). Everything it changes can be undone in Reverter / Backups.
/// </summary>
internal static class RepairView
{
    /// <summary>Detection only: never writes. Works without administrator except for the boot configuration (BCD).</summary>
    public static RepairScan Scan(AppServices app, TimeSpan? budget = null) =>
        Scan(app.Repairs, app.Engine.Detect, app.Log, budget);

    internal static RepairScan Scan(IReadOnlyList<TweakDefinition> definitions,
        Func<TweakDefinition, IReadOnlyList<SettingChange>> detect, IActionLog log, TimeSpan? budget = null)
    {
        (TweakDefinition Repair, IReadOnlyList<SettingChange> Changes, string? Error) Detect(TweakDefinition repair)
        {
            try { return (repair, detect(repair), null); }
            catch (Exception error) when (error is not OutOfMemoryException) { return (repair, [], error.Message); }
        }

        if (budget is null)
            return Finish(definitions.Select(Detect));

        var reads = definitions.Select(repair => Task.Run(() => Detect(repair))).ToArray();
        // Slow providers may outlive the caller. Keep results from independent reads that completed.
        Task.WhenAll(reads).Wait(budget.Value);
        return Finish(reads.Select((task, index) => task.IsCompletedSuccessfully ? task.Result : (definitions[index], [], Strings.T("optimizer.readTimeout"))));

        RepairScan Finish(IEnumerable<(TweakDefinition Repair, IReadOnlyList<SettingChange> Changes, string? Error)> results)
        {
            var found = new List<(TweakDefinition, IReadOnlyList<SettingChange>)>();
            var unreadable = new List<(TweakDefinition, string)>();
            foreach (var (repair, changes, error) in results)
            {
                if (error is not null)
                    unreadable.Add((repair, error));
                else if (changes.Count > 0)
                    found.Add((repair, changes));
            }
            log.Info($"Varredura de reparos: {found.Count} alteração(ões) suspeita(s), {unreadable.Count} item(ns) sem leitura.");
            return new RepairScan(found, unreadable);
        }
    }

    public static void Run(AppServices app, ConsoleUi ui)
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.a90453e3db599031") +
            global::NovaisBoost.Core.Strings.T("legacy.0fc3b65de6af5190") +
            global::NovaisBoost.Core.Strings.T("legacy.bbe825ee2a4d979c"));
        if (FindRecentCrashSuggestion(app) is { } suggestion)
            SuggestRevert(app, suggestion);
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var before = Core.Diagnostics.Evaluate(app.Pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var scan = Spin(() => Scan(app));
        Draw(scan);
        if (scan.Found.Count > 0 && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.2873f8daaccb2ded")))
        {
            ui.ReviewAndApply(scan.Found.Select(item => item.Repair), RunReportFactory.RepairScanResults(scan), includeBatchAsRepairs: true);
            return;
        }
        var files = SaveRunReport(app, scan, startedAt, timer.Elapsed, before, before,
            Path.Combine(app.DataDirectory, "relatorios"), DiagnosticHistoryStore.UserReportsDirectory);
        RunReportFileStore.ShowSavedAndOfferBeta(app, files);
    }

    public static RunReportFileSet SaveRunReport(AppServices app, RepairScan scan, DateTimeOffset startedAt,
        TimeSpan duration, DiagnosticReport? before, DiagnosticReport? after,
        string preferredDirectory, string fallbackDirectory)
    {
        var report = RunReportFactory.Create(app, startedAt, duration, RunReportMode.Simulation,
            before: before, after: after, repairs: RunReportFactory.RepairScanResults(scan));
        var files = RunReportFileStore.SaveForApp(app, report, preferredDirectory, fallbackDirectory);
        return files;
    }

    internal static CrashAfterAdjustmentSuggestion? FindRecentCrashSuggestion(AppServices app)
    {
        try
        {
            var snapshot = app.Snapshots.GetActive();
            if (snapshot is null || !File.Exists(snapshot.Path))
                return null;
            var updatedAt = new DateTimeOffset(File.GetLastWriteTimeUtc(snapshot.Path), TimeSpan.Zero);
            return CrashAfterAdjustment.Find(snapshot, app.AllTweaks, app.Pc.Deep?.Events?.GameCrashEvents ?? [], updatedAt);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            app.Log.Warning(Strings.T("repair.crashHistoryUnavailable", error.Message));
            return null;
        }
    }

    private static void SuggestRevert(AppServices app, CrashAfterAdjustmentSuggestion suggestion)
    {
        DrawCrashNotice(suggestion, includeTerminalHint: false);
        if (!ConsoleUi.Confirm(Strings.T("repair.crashPreviewRevert")))
            return;

        var changes = app.Engine.RevertLatest(suggestion.TweakIds);
        ConsoleUi.DrawPreview(changes);
        if (changes.Count == 0 || !ConsoleUi.Confirm(Strings.T("repair.crashApplyRevert")))
            return;
        app.Engine.RevertLatest(suggestion.TweakIds, dryRun: false, reviewedChanges: changes);
        app.Refresh();
        AnsiConsole.MarkupLine(Strings.T("repair.crashReverted"));
    }

    /// <summary>Read-only listing used by the --reparar command line option and by the menu.</summary>
    public static void Draw(RepairScan scan, CrashAfterAdjustmentSuggestion? suggestion = null,
        bool showTerminalHint = false)
    {
        if (suggestion is not null)
            DrawCrashNotice(suggestion, includeTerminalHint: showTerminalHint);
        if (scan.Found.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.9fa0070c0a6e2a05"));
        else
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.3405f058de9d1006", ((object?)(scan.Found.Count) ?? string.Empty)));
            foreach (var (repair, changes) in scan.Found)
            {
                AnsiConsole.MarkupLine($"  [bold]• {Markup.Escape(repair.DisplayName)}[/] [grey]({changes.Count} valor(es))[/]");
                AnsiConsole.MarkupLine($"    [grey]{Markup.Escape(repair.DisplayDescription)}[/]");
                foreach (var change in changes)
                    AnsiConsole.MarkupLine($"    {Markup.Escape(change.Target)}: [red]{Markup.Escape(change.Current)}[/] → [green]{Markup.Escape(change.Expected)}[/]");
            }
        }
        foreach (var (repair, reason) in scan.Unreadable)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.84aae5073d0c9f31", ((object?)(Markup.Escape(repair.DisplayName)) ?? string.Empty), ((object?)(Markup.Escape(reason)) ?? string.Empty)));
    }

    private static void DrawCrashNotice(CrashAfterAdjustmentSuggestion suggestion, bool includeTerminalHint)
    {
        AnsiConsole.MarkupLine(Strings.T("repair.crashAfterAdjustment", suggestion.Category,
            suggestion.AppliedAt.ToLocalTime(), suggestion.CrashAt.ToLocalTime()));
        foreach (var name in suggestion.TweakNames)
            AnsiConsole.MarkupLine($"  • {Markup.Escape(name)}");
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("repair.crashCorrelationOnly"))}[/]");
        if (includeTerminalHint)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("repair.crashOpenTerminal"))}[/]");
    }

    private static T Spin<T>(Func<T> work)
    {
        T result = default!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(new Color(168, 85, 247)))
            .Start(global::NovaisBoost.Core.Strings.T("legacy.78c4bb285a73b42e"), _ => result = work());
        return result;
    }
}
