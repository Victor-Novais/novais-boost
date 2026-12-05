using NovaisBoost.Core;
using Spectre.Console;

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
        var scan = Spin(() => Scan(app));
        Draw(scan);
        if (scan.Found.Count > 0 && ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.2873f8daaccb2ded")))
            ui.ReviewAndApply(scan.Found.Select(item => item.Repair));
    }

    /// <summary>Read-only listing used by the --reparar command line option and by the menu.</summary>
    public static void Draw(RepairScan scan)
    {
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

    private static T Spin<T>(Func<T> work)
    {
        T result = default!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(new Color(168, 85, 247)))
            .Start(global::NovaisBoost.Core.Strings.T("legacy.78c4bb285a73b42e"), _ => result = work());
        return result;
    }
}
