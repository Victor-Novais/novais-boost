using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using System.Text.Json;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>An A/B test in progress, saved after every step so it survives the reboot some groups need.</summary>
internal sealed record ProofState(
    string Game, string Executable, string Group, int Rounds, int Seconds, DateTimeOffset CreatedAt,
    List<BenchmarkRun> Before, List<BenchmarkRun> After,
    string[]? AppliedIds = null, string[]? AppliedNames = null, bool NeedsReboot = false, DateTimeOffset? AppliedAt = null,
    DiagnosticReport? DiagnosisBefore = null, RunReportTweakResult[]? AppliedResults = null);

/// <summary>
/// "Provar ajustes": benchmark before → apply ONE group of tweaks → reboot if needed → benchmark after → statistical verdict.
/// The verdict becomes local evidence (evidence.json) and an HTML report; a group that did not help can be reverted alone.
/// </summary>
internal sealed class ProofView(AppServices app, ConsoleUi ui, Func<DateTimeOffset?, bool>? rebootedSince = null)
{
    private const int RoundSeconds = 60;
    private static readonly Color Purple = new(168, 85, 247);

    private string StatePath => Path.Combine(app.DataDirectory, "benchmarks", "prova-em-andamento.json");

    public void Run()
    {
        var presentMon = Benchmark.FindPresentMon(app.DataDirectory, app.Log);
        if (presentMon is null)
        {
            Views.PresentMonMissing(app);
            return;
        }

        var state = Load();
        if (state is not null)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.4b6c659afbd0c566", ((object?)(Markup.Escape(state.Group)) ?? string.Empty), ((object?)(Markup.Escape(state.Game)) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.545b1272d5dc5ba3", ((object?)(state.Before.Count) ?? string.Empty), ((object?)(state.Rounds) ?? string.Empty), ((object?)(state.After.Count) ?? string.Empty), ((object?)(state.Rounds) ?? string.Empty)));
            AnsiConsole.MarkupLine($"{ConsoleUi.Item("C", "Continuar")}   {ConsoleUi.Item("D", global::NovaisBoost.Core.Strings.T("legacy.3db13833a31c64f7"))}   {ConsoleUi.Item(0, "Voltar")}");
            switch (ConsoleUi.ReadChoice()?.ToUpperInvariant())
            {
                case "C":
                    break;
                case "D":
                    Discard();
                    AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c83f5b9c29d792ba"));
                    return;
                default:
                    return;
            }
        }
        else
        {
            state = Start();
            if (state is null)
                return;
        }

        if (!CaptureRounds(presentMon, state, after: false))
            return;

        if (state.AppliedIds is null)
        {
            state = Apply(state);
            if (state is null)
                return;
        }

        if (state.NeedsReboot && !(rebootedSince?.Invoke(state.AppliedAt) ?? RebootedSince(state.AppliedAt)))
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.4b4843ce091161e4") +
                global::NovaisBoost.Core.Strings.T("legacy.ae558ae89656449a"));
            return;
        }

        if (!CaptureRounds(presentMon, state, after: true))
            return;
        Finish(state);
    }

    private ProofState? Start()
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.67e04a55f0668959", ((object?)(BenchmarkSession.MinRounds) ?? string.Empty), ((object?)(BenchmarkSession.MaxRounds) ?? string.Empty), ((object?)(RoundSeconds) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.53f746fc697e3749") +
            global::NovaisBoost.Core.Strings.T("legacy.9a04fcaac4d4d360"));
        var game = Views.PickGame(app);
        if (game is null)
            return null;

        var groups = Spin(global::NovaisBoost.Core.Strings.T("legacy.df64a8572b1d6ef3"), PendingGroups);
        if (groups.Count == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.68d0e5227bb2ee72"));
            return null;
        }
        for (var index = 0; index < groups.Count; index++)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.2675563ea1a785ad", ((object?)(ConsoleUi.Item(index + 1, groups[index].Group)) ?? string.Empty), ((object?)(groups[index].Count) ?? string.Empty)));
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.f1343534fd5fdc3a"));
        if (!int.TryParse(Console.ReadLine(), out var chosen) || chosen < 1 || chosen > groups.Count)
            return null;

        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.4e3745f4e51531d1", ((object?)(BenchmarkSession.MinRounds) ?? string.Empty), ((object?)(BenchmarkSession.MaxRounds) ?? string.Empty), ((object?)(BenchmarkSession.MinRounds) ?? string.Empty)));
        var rounds = int.TryParse(Console.ReadLine(), out var typed) ? Math.Clamp(typed, BenchmarkSession.MinRounds, BenchmarkSession.MaxRounds)
            : BenchmarkSession.MinRounds;

        var diagnosisBefore = Core.Diagnostics.Evaluate(app.Pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var state = new ProofState(game.Value.Name, game.Value.Exe, groups[chosen - 1].Group, rounds, RoundSeconds,
            DateTimeOffset.Now, [], [], DiagnosisBefore: diagnosisBefore);
        Save(state);
        app.Log.Info($"Teste A/B iniciado: grupo {state.Group}, {state.Game}, {rounds} rodadas.");
        return state;
    }

    /// <summary>Categories with at least one tweak that is compatible, allowed by the hardware profile and not applied yet.</summary>
    private IReadOnlyList<(string Group, int Count)> PendingGroups()
    {
        var avoided = app.AvoidedTweaks;
        return app.AllTweaks
            .Where(tweak => !avoided.Contains(tweak.Id) && app.Engine.CheckCompatibility(tweak) is null)
            .Where(tweak =>
            {
                try
                {
                    return app.Engine.Detect(tweak).Count > 0;
                }
                catch (Exception error) when (error is not OutOfMemoryException)
                {
                    return false;
                }
            })
            .GroupBy(tweak => tweak.Category, StringComparer.CurrentCulture)
            .Select(group => (group.Key, group.Count()))
            .OrderBy(group => group.Key, StringComparer.CurrentCulture).ToArray();
    }

    private bool CaptureRounds(string presentMon, ProofState state, bool after)
    {
        var runs = after ? state.After : state.Before;
        var side = after ? "depois" : "antes";
        while (runs.Count < state.Rounds)
        {
            var round = runs.Count + 1;
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.8d8611b856e21482", ((object?)(round) ?? string.Empty), ((object?)(state.Rounds) ?? string.Empty), ((object?)(side) ?? string.Empty), ((object?)(Markup.Escape(state.Game)) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.e0d29a26342dfa5e", ((object?)(BenchmarkSession.WarmupSeconds) ?? string.Empty)));
            if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.6f1cd798bc704ea9")))
            {
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.455a5fbd4d568dd2"));
                return false;
            }
            try
            {
                var run = Spin($"Capturando {state.Seconds} s...", () => app.ViewTools.Capture(presentMon, state.Executable, state.Game,
                    $"prova-{side}-{round}", state.Seconds, app, BenchmarkSession.WarmupSeconds));
                runs.Add(run);
                Save(state);
                Views.DrawRun(run);
            }
            catch (Exception error) when (error is InvalidOperationException or InvalidDataException or TimeoutException or IOException)
            {
                app.Log.Warning($"Rodada {round} ({side}) falhou: {error.Message}");
                AnsiConsole.MarkupLine($"[red]{Markup.Escape(error.Message)}[/]");
                if (!ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.62a18ee6a4074490")))
                    return false;
            }
        }
        return true;
    }

    private ProofState? Apply(ProofState state)
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c0daf2a1ca3efb42", ((object?)(Markup.Escape(state.Group)) ?? string.Empty)));
        var candidates = app.AllTweaks.Where(tweak => string.Equals(tweak.Category, state.Group, StringComparison.Ordinal)).ToArray();
        var batchResults = ui.ReviewAndApply(candidates, collectOpinion: false);
        var applied = batchResults.Where(result => result.Error is null && result.Changes.Count > 0).ToArray();
        if (applied.Length == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.432635e6211d5b6c"));
            return null;
        }
        state = state with
        {
            AppliedIds = applied.Select(result => result.Tweak.Id).ToArray(),
            AppliedNames = applied.Select(result => result.Tweak.DisplayName).ToArray(),
            NeedsReboot = applied.Any(result => result.Tweak.RequiresReboot),
            AppliedAt = DateTimeOffset.Now,
            AppliedResults = batchResults.Select(result => new RunReportTweakResult(result.Tweak.DisplayName,
                result.Outcome ?? new TweakOutcome(result.Tweak.Id,
                    result.Error is null ? TweakOutcomeStatus.AppliedUnverified : TweakOutcomeStatus.Failed,
                    Error: result.Error), result.Tweak.RequiresReboot)).ToArray()
        };
        Save(state);
        return state;
    }

    private void Finish(ProofState state)
    {
        var result = BenchmarkSession.Evaluate(state.Before.Select(run => run.Stats).ToArray(), state.After.Select(run => run.Stats).ToArray());
        DrawResult(state, result);

        var oneLow = result[BenchmarkMetric.OnePercentLowFps];
        var average = result[BenchmarkMetric.AverageFps];
        var evidence = app.LocalEvidence.With(state.AppliedIds!.Select(id => new LocalEvidenceEntry(id, state.Group, state.Game,
            result.Overall, average.ChangePercent, oneLow.ChangePercent, oneLow.CiLowPercent, oneLow.CiHighPercent, DateTimeOffset.Now,
            result.GainIndex?.ChangePercent, result.GainIndex?.CiLowPercent, result.GainIndex?.CiHighPercent,
            result.GainIndex?.CoefficientOfVariationPercent)));
        evidence.Save(app.DataDirectory);
        CommunityClient.Send(app, evidence.Entries.TakeLast(state.AppliedIds!.Length).ToArray());
        app.Refresh();

        var (runReport, reportFiles) = SaveReport(state, result);
        app.Log.Info($"Teste A/B de {state.Group} em {state.Game}: {BenchmarkSession.Describe(result.Overall)} " +
            (result.GainIndex is { } gainIndex ? GainIndexAnalysis.Describe(gainIndex) : Strings.T("gain.unavailable")) +
            " " + Strings.T("gain.reportPath", reportFiles.Html));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.aab9eeed52bb5bc5", ((object?)(Markup.Escape(reportFiles.Html)) ?? string.Empty)));
        Discard();

        if (result.Overall != Verdict.RealGain &&
            ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.03451f7ce50bf6ac", ((object?)(state.Group) ?? string.Empty), ((object?)(BenchmarkSession.Describe(result.Overall)) ?? string.Empty))))
            RevertGroup(state.AppliedIds!);
        if (RunReportOpinion.HasAppliedAdjustment(runReport))
        {
            runReport = runReport with { TesterOpinion = RunReportOpinion.Ask() };
            RunReportFileStore.UpdateForApp(app, reportFiles, runReport);
        }
        if (ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.4a5ae11110a2f745")))
            OpenReport(reportFiles.Html, app.Log);
    }

    private void RevertGroup(string[] ids)
    {
        var changes = app.Engine.RevertLatest(ids);
        ConsoleUi.DrawPreview(changes);
        if (changes.Count == 0 || !ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.ad2d91b8077dce52")))
            return;
        app.Engine.RevertLatest(ids, dryRun: false, reviewedChanges: changes);
        app.Refresh();
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.5f2e20a99370d4cb"));
    }

    private static void DrawResult(ProofState state, SessionResult result)
    {
        var table = new Table().Title($"[bold]{Markup.Escape(state.Group)} · {Markup.Escape(state.Game)}[/]").Border(TableBorder.Rounded).BorderColor(Purple)
            .AddColumn("Métrica").AddColumn(new TableColumn("Antes").RightAligned()).AddColumn(new TableColumn("Depois").RightAligned())
            .AddColumn(new TableColumn("Diferença").RightAligned()).AddColumn(new TableColumn("IC 95%").RightAligned()).AddColumn("Veredito");
        foreach (var metric in result.Metrics)
        {
            var format = metric.Metric == BenchmarkMetric.P99FrameTimeMs ? "0.0" : "0";
            var canPresent = GainIndexAnalysis.CanPresentNumericGain(metric, result.GainIndex);
            var change = canPresent ? $"{metric.ChangePercent:+0.0;-0.0;0.0}%"
                : result.GainIndex?.IsUnstable == true ? Strings.T("gain.unstableShort") : Strings.T("problems.noProvenGain");
            var interval = canPresent
                ? $"{metric.CiLowPercent:+0.0;-0.0;0.0}% a {metric.CiHighPercent:+0.0;-0.0;0.0}%"
                : "—";
            var verdict = canPresent ? VerdictMarkup(metric.Verdict)
                : Markup.Escape(result.GainIndex?.IsUnstable == true ? Strings.T("gain.unstableShort") : Strings.T("problems.noProvenGain"));
            table.AddRow(BenchmarkSession.Name(metric.Metric),
                $"{metric.Before.Mean.ToString(format, CultureInfo.CurrentCulture)} ± {metric.Before.StdDev.ToString(format, CultureInfo.CurrentCulture)}",
                $"{metric.After.Mean.ToString(format, CultureInfo.CurrentCulture)} ± {metric.After.StdDev.ToString(format, CultureInfo.CurrentCulture)}",
                change, interval,
                verdict);
        }
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.7910f5c153fc49c2", ((object?)(VerdictMarkup(result.Overall)) ?? string.Empty), ((object?)(Markup.Escape(BenchmarkSession.Name(BenchmarkMetric.OnePercentLowFps))) ?? string.Empty), ((object?)(BenchmarkSession.Resamples) ?? string.Empty)));
        if (result.GainIndex is { } gainIndex)
        {
            AnsiConsole.MarkupLine("GN-01: " + Markup.Escape(GainIndexAnalysis.Describe(gainIndex)));
            AnsiConsole.MarkupLine("GN-02: " + Markup.Escape(GainIndexAnalysis.DescribeStability(gainIndex)));
        }
        else
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("gain.unavailable")));
        if (state.After.Concat(state.Before).Select(run => run.Stats.Bottleneck).FirstOrDefault(item => item != Bottleneck.Unknown) is var bottleneck and not Bottleneck.Unknown)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.fede15636137bfc3", ((object?)(Markup.Escape(BenchmarkReport.Describe(bottleneck))) ?? string.Empty)));
    }

    private static string VerdictMarkup(Verdict verdict) => verdict switch
    {
        Verdict.RealGain => "[bold green]Ganho real[/]",
        Verdict.Worse => "[bold red]Piorou[/]",
        _ => global::NovaisBoost.Core.Strings.T("legacy.7b3942dcc43ccaf1")
    };

    private (RunReport Report, RunReportFileSet Files) SaveReport(ProofState state, SessionResult result)
    {
        var pc = app.Pc;
        var hardware = new List<string>();
        if (pc.Cpu is { } cpu)
            hardware.Add($"CPU: {cpu.Name}");
        hardware.AddRange(pc.Gpus.Where(gpu => gpu.IsDiscrete).Select(gpu => $"GPU: {gpu.Name} (driver {gpu.DriverVersion ?? "?"})"));
        if (pc.Memory is { } memory)
            hardware.Add($"RAM: {Math.Round(memory.TotalBytes / 1_073_741_824d)} GB");
        hardware.Add($"Windows: {pc.Os.Caption} {pc.Os.DisplayVersion} (build {pc.Os.Build})");

        var now = DateTimeOffset.Now;
        var html = BenchmarkReport.Html(new BenchmarkReportInput(Program.Version, now, state.Game, state.Group, hardware,
            state.AppliedNames ?? [], result, state.Before.Select(run => run.Stats).ToArray(), state.After.Select(run => run.Stats).ToArray(),
            state.Before.LastOrDefault()?.Timeline, state.After.LastOrDefault()?.Timeline,
            Core.Telemetry.TelemetryReport.Rows(state.Before.LastOrDefault()?.Telemetry ?? []),
            Core.Telemetry.TelemetryReport.Rows(state.After.LastOrDefault()?.Telemetry ?? []),
            state.Before.LastOrDefault()?.Insights, state.After.LastOrDefault()?.Insights));
        var folder = Path.Combine(app.DataDirectory, "reports");
        Directory.CreateDirectory(folder);
        var path = Path.Combine(folder, BenchmarkReport.FileName(now));
        File.WriteAllText(path, html);

        var average = result[BenchmarkMetric.AverageFps];
        var onePercentLow = result[BenchmarkMetric.OnePercentLowFps];
        static double? AverageLatency(IReadOnlyList<BenchmarkRun> runs)
        {
            var values = runs.Select(run => run.Stats.AveragePcLatencyMs).OfType<double>().ToArray();
            return values.Length == 0 ? null : values.Average();
        }
        var gain = result.GainIndex;
        var measurement = new RunReportAbMeasurement(state.Game, Math.Min(state.Before.Count, state.After.Count),
            average.Before.Mean, average.After.Mean, onePercentLow.Before.Mean, onePercentLow.After.Mean,
            AverageLatency(state.Before), AverageLatency(state.After), gain?.ChangePercent,
            gain is null ? null : new RunReportConfidenceInterval(gain.CiLowPercent, gain.CiHighPercent, 95),
            gain?.CoefficientOfVariationPercent);
        var appliedResults = state.AppliedResults ?? (state.AppliedIds ?? []).Select((id, index) =>
        {
            var tweak = app.AllTweaks.FirstOrDefault(item => item.Id == id);
            return new RunReportTweakResult((state.AppliedNames ?? []).ElementAtOrDefault(index) ?? tweak?.DisplayName ?? id,
                new TweakOutcome(id, TweakOutcomeStatus.AppliedUnverified), tweak?.RequiresReboot == true);
        }).ToArray();
        var plan = RunReportFactory.PlanForResults(appliedResults);
        var diagnosisBefore = state.DiagnosisBefore ?? Core.Diagnostics.Evaluate(pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var diagnosisAfter = Core.Diagnostics.Evaluate(pc, DateOnly.FromDateTime(DateTime.Now), app.Settings.PcOrDefault);
        var runReport = RunReportFactory.Create(app, state.CreatedAt, DateTimeOffset.Now - state.CreatedAt,
            RunReportMode.Apply, state.Game, before: diagnosisBefore, after: diagnosisAfter,
            planOverride: plan, tweakResultsOverride: appliedResults, measurement: measurement);
        var files = RunReportFileStore.SaveForApp(app, runReport, Path.Combine(app.DataDirectory, "relatorios"),
            DiagnosticHistoryStore.UserReportsDirectory);
        RunReportFileStore.ShowSavedAndOfferBeta(app, files);
        return (runReport, files);
    }

    /// <summary>Opens through explorer.exe so the browser starts as the normal user, not elevated like this app.</summary>
    public static void OpenReport(string path, IActionLog log)
    {
        try
        {
            using var process = Process.Start(new ProcessStartInfo(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "explorer.exe"))
            {
                ArgumentList = { path }, UseShellExecute = false
            });
            log.Info($"Relatório aberto: {path}.");
        }
        catch (System.ComponentModel.Win32Exception error)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.2a74b5ff8bf5ed95", ((object?)(Markup.Escape(error.Message)) ?? string.Empty)));
        }
    }

    public static string? LatestReport(string dataDirectory) => LatestReport(dataDirectory, DiagnosticHistoryStore.UserReportsDirectory);

    /// <param name="userReportsDirectory">The per-user fallback folder; tests pass null so they never read the real profile.</param>
    public static string? LatestReport(string dataDirectory, string? userReportsDirectory)
    {
        var folders = new[] { Path.Combine(dataDirectory, "relatorios"), userReportsDirectory }.OfType<string>();
        var latestRunReport = folders.Where(Directory.Exists).SelectMany(folder => Directory.EnumerateFiles(folder, "*.html"))
            .Where(file => Regex.IsMatch(Path.GetFileName(file), @"^\d{8}-\d{6}-.+\.html$", RegexOptions.CultureInvariant))
            .OrderByDescending(file => Path.GetFileNameWithoutExtension(file), StringComparer.Ordinal).FirstOrDefault();
        if (latestRunReport is not null)
            return latestRunReport;
        var legacyFolder = Path.Combine(dataDirectory, "reports");
        return Directory.Exists(legacyFolder)
            ? Directory.EnumerateFiles(legacyFolder, "benchmark-*.html").OrderByDescending(file => file, StringComparer.Ordinal).FirstOrDefault()
            : null;
    }

    private static bool RebootedSince(DateTimeOffset? appliedAt) =>
        appliedAt is null || DateTimeOffset.Now - TimeSpan.FromMilliseconds(Environment.TickCount64) > appliedAt;

    private ProofState? Load()
    {
        if (!File.Exists(StatePath))
            return null;
        try
        {
            return JsonSerializer.Deserialize<ProofState>(File.ReadAllText(StatePath), ReportStore.Json);
        }
        catch (JsonException error)
        {
            app.Log.Warning($"Teste A/B salvo ilegível, descartado: {error.Message}");
            Discard();
            return null;
        }
    }

    private void Save(ProofState state)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(StatePath)!);
        File.WriteAllText(StatePath, JsonSerializer.Serialize(state, ReportStore.Json));
    }

    private void Discard() => File.Delete(StatePath);

    private static T Spin<T>(string message, Func<T> work)
    {
        T result = default!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(Purple)).Start(message, _ => result = work());
        return result;
    }
}
