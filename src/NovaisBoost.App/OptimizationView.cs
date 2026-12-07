using System.Text.Json;
using System.Diagnostics;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class OptimizationView
{
    internal static TweakPlan RecommendedPlan(AppServices app)
    {
        var recommended = app.Profiles.SelectMany(profile => profile.Tweaks).Append("game-mode").ToHashSet(StringComparer.Ordinal);
        return TweakPlanSelector.Select(
            app.StaticTweaks.Where(tweak => recommended.Contains(tweak.Id)),
            TweakLevel.Competitive,
            blockingReason: tweak =>
            {
                if (app.ManagedPc.IsManaged)
                    return TweakOutcomeReason.ManagedPc;
                if (AntiCheatCatalog.Embedded.TweakWarning(tweak, app.Games) is not null)
                    return TweakOutcomeReason.AntiCheat;
                if (app.HardwareCoverage.SafeOnly && tweak.Level > TweakLevel.Safe)
                    return TweakOutcomeReason.Hardware;
                if (tweak.Compat.Os is { } os &&
                    Compatibility.CheckOs(os, app.Pc.Os.Build, app.Pc.Os.Caption) is not null)
                    return TweakOutcomeReason.WindowsVersion;
                return app.Engine.CheckCompatibility(tweak) is not null ? TweakOutcomeReason.Hardware : null;
            },
            isProven: tweak => TweakLevels.IsProven(tweak, app.LocalEvidence, app.CommunityEvidence),
            deselected: app.AvoidedTweaks);
    }

    internal static int Run(AppServices app, string? gameId, bool vrr, bool confirm, bool json,
        string? reportsDirectory = null, string? fallbackReportsDirectory = null)
    {
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var before = Core.Diagnostics.Evaluate(app.Pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var game = gameId is null ? null : DataCatalog.Games().FirstOrDefault(item => item.Id.Equals(gameId, StringComparison.OrdinalIgnoreCase));
        if (gameId is not null && game?.Guide is null)
        {
            var error = Strings.T("optimization.unknownGame", gameId);
            if (json)
                ReadOnlyCommand.WriteJson(Console.Out, new { error });
            else
                AnsiConsole.WriteLine(error);
            return 2;
        }

        var selection = game is null
            ? RecommendedPlan(app)
            : new TweakPlan(GameTweaks(app, game, vrr), []);
        var ui = new ConsoleUi(app);
        var scan = ui.CollectSimulation(selection.Included, selection.Excluded);
        var warnings = ui.AntiCheatWarnings(scan.Pending);
        var plan = ReadOnlyCommand.SimulationReport(TweakLevel.Competitive, scan, warnings, app.HardwareCoverage);
        var guide = game?.Guide is { } reference ? new { text = Strings.T(reference.Text), source = reference.Source } : null;
        if (!confirm || scan.Pending.Count == 0)
        {
            var outcomeCoverage = OutcomeCoverage(scan);
            timer.Stop();
            var simulationRunReport = RunReportFactory.Create(app, startedAt, timer.Elapsed, RunReportMode.Simulation,
                game?.Id, TweakLevel.Competitive, before, scan: scan);
            var files = RunReportFileStore.SaveForApp(app, simulationRunReport,
                reportsDirectory ?? Path.Combine(app.DataDirectory, "relatorios"),
                fallbackReportsDirectory ?? DiagnosticHistoryStore.UserReportsDirectory);
            if (json)
                ReadOnlyCommand.WriteJson(Console.Out, new OptimizationReport
                {
                    SchemaVersion = OptimizationReport.CurrentSchemaVersion,
                    Applied = false,
                    Game = game?.Id,
                    Guide = ToElement(guide),
                    Before = ToElement(before),
                    Plan = ToElement(plan),
                    PlannedAdjustments = outcomeCoverage.PlannedAdjustments,
                    KnownResults = outcomeCoverage.KnownResults,
                    ResultsKnownPercent = outcomeCoverage.ResultsKnownPercent,
                    ExecutionComplete = outcomeCoverage.ExecutionComplete,
                    MissingResults = outcomeCoverage.MissingTweakIds,
                    RunReportFiles = files
                });
            else
            {
                if (game?.Guide is { } manual)
                    Views.DrawGameGuide(manual);
                if (game is not null && selection.Included.Count == 0)
                    AnsiConsole.WriteLine(Strings.T("guides.presetUnavailable"));
                DrawPlan(before, scan, warnings);
                RunReportFileStore.ShowSavedAndOfferBeta(app, files);
            }
            return confirm && game is not null && selection.Included.Count == 0 ? 2 : 0;
        }

        var reviewed = scan.Pending.ToDictionary(item => item.Tweak.Id, item => item.Changes, StringComparer.Ordinal);
        var results = app.Engine.ApplyBatch(scan.Pending.Select(item => item.Tweak).ToArray(), reviewed);
        var reboot = results.Any(result => result.Error is null && result.Changes.Count > 0 && result.Tweak.RequiresReboot);
        if (reboot)
            ArmBootProtection(app);

        app.Refresh();
        var after = reboot ? null : Core.Diagnostics.Evaluate(app.Pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var checks = ui.CollectSimulation(results.Where(result => result.Error is null).Select(result => result.Tweak));
        var resultCoverage = OutcomeCoverage(scan, results.Select(result => result.Outcome).OfType<TweakOutcome>());
        var report = new OptimizationReport
        {
            SchemaVersion = OptimizationReport.CurrentSchemaVersion,
            Applied = results.Any(result => result.Error is null && result.Changes.Count > 0),
            Game = game?.Id,
            Guide = ToElement(guide),
            Before = ToElement(before),
            After = ToElement(after),
            RequiresReboot = reboot,
            Plan = ToElement(plan),
            Results = results.Select(result => new OptimizationReportResult
            {
                Id = result.Tweak.Id,
                Changes = ToElement(result.Changes),
                Error = result.Error,
                Outcome = result.Outcome
            }).ToArray(),
            PlannedAdjustments = resultCoverage.PlannedAdjustments,
            KnownResults = resultCoverage.KnownResults,
            ResultsKnownPercent = resultCoverage.ResultsKnownPercent,
            ExecutionComplete = resultCoverage.ExecutionComplete,
            MissingResults = resultCoverage.MissingTweakIds,
            Verified = checks.AlreadyApplied,
            PendingVerification = ToElement(checks.Pending.Select(item => item.Tweak.Id).ToArray()),
            UnreadableVerification = ToElement(checks.Skipped.Select(item => new { item.Tweak.Id, item.Reason }).ToArray()),
            Performance = "benchmark-required",
            Backup = ToElement(app.Snapshots.GetActive())
        };
        timer.Stop();
        var runReport = RunReportFactory.Create(app, startedAt, timer.Elapsed, RunReportMode.Apply,
            game?.Id, TweakLevel.Competitive, before, after, scan, results);
        if (!json && RunReportOpinion.HasAppliedAdjustment(runReport))
            runReport = RunReportOpinion.Collect(runReport);
        var runFiles = RunReportFileStore.SaveForApp(app, runReport,
            reportsDirectory ?? Path.Combine(app.DataDirectory, "relatorios"),
            fallbackReportsDirectory ?? DiagnosticHistoryStore.UserReportsDirectory);
        report = report with { RunReportFiles = runFiles };
        var directory = Directory.CreateDirectory(Path.Combine(app.DataDirectory, "reports"));
        var path = Path.Combine(directory.FullName, $"otimizacao-{Guid.NewGuid():N}.json");
        File.WriteAllText(path, JsonSerializer.Serialize(report, ReportStore.Json));
        app.Log.Info(Strings.T("optimization.report", path));
        if (json)
            ReadOnlyCommand.WriteJson(Console.Out, new { path, report });
        else
        {
            AnsiConsole.WriteLine(Strings.T("optimization.report", path));
            RunReportFileStore.ShowSavedAndOfferBeta(app, runFiles);
            AnsiConsole.WriteLine(Strings.T(reboot ? "optimization.reboot" : "optimization.proof"));
            foreach (var failure in results.Where(result => result.Error is not null))
                AnsiConsole.WriteLine($"{failure.Tweak.Id} · {failure.Error}");
        }
        return results.Any(result => result.Error is not null) ? 3 : 0;
    }

    private static JsonElement? ToElement<T>(T? value) where T : class =>
        value is null ? null : JsonSerializer.SerializeToElement(value, ReportStore.Json);

    private static TweakOutcomeCoverage OutcomeCoverage(SimulationScan scan, IEnumerable<TweakOutcome>? applied = null)
    {
        var planned = scan.Pending.Select(item => item.Tweak.Id)
            .Concat(scan.Excluded.Select(item => item.Tweak.Id))
            .Concat(scan.AlreadySet.Select(item => item.TweakId));
        var known = scan.Excluded.Select(item => item.Outcome)
            .Concat(scan.AlreadySet)
            .Concat(applied ?? []);
        return TweakOutcomeCoverage.Calculate(planned, known);
    }

    private static TweakDefinition[] GameTweaks(AppServices app, GameDefinition game, bool vrr)
    {
        var installed = app.Games.Where(item => item.Game.Id == game.Id).ToArray();
        var hz = app.Pc.Displays.Select(display => display.MaxHz).DefaultIfEmpty().Max();
        return app.ViewTools.GamePresets(installed).SelectMany(item =>
            GamePresets.Build(item.Preset, item.Files, FrameCap.For(hz, vrr, item.Preset.Reflex))).ToArray();
    }

    private static void DrawPlan(DiagnosticReport before, SimulationScan scan, Dictionary<string, string> warnings)
    {
        AnsiConsole.WriteLine(Strings.T("optimization.preview", before.Score));
        foreach (var (tweak, changes) in scan.Pending)
        {
            AnsiConsole.WriteLine(tweak.DisplayName);
            if (warnings.TryGetValue(tweak.Id, out var warning))
                AnsiConsole.WriteLine(warning);
            ConsoleUi.DrawPreview(changes);
        }
        foreach (var exclusion in scan.Excluded)
        {
            var reason = TweakOutcomeText.Reason(exclusion.Outcome.Reason ?? TweakOutcomeReason.Unreadable);
            if (!string.IsNullOrWhiteSpace(exclusion.Outcome.Error))
                reason += $": {exclusion.Outcome.Error}";
            AnsiConsole.WriteLine(Strings.T("optimization.excluded", exclusion.Tweak.DisplayName, reason));
        }
    }

    private static void ArmBootProtection(AppServices app)
    {
        try { BootProtection.Arm(app, app.Owner); }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            app.Log.Warning(error.Message);
        }
    }
}
