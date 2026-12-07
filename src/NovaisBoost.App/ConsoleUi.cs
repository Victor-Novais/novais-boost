using System.Diagnostics;
using System.Globalization;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record SimulationScan(
    List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> Pending,
    List<(TweakDefinition Tweak, string Reason)> Skipped,
    int AlreadyApplied,
    List<TweakPlanExclusion> Excluded,
    List<TweakOutcome> AlreadySet)
{
    // Preserve the original three-value deconstruction used by existing screens and tests.
    public void Deconstruct(
        out List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> pending,
        out List<(TweakDefinition Tweak, string Reason)> skipped,
        out int alreadyApplied)
    {
        pending = Pending;
        skipped = Skipped;
        alreadyApplied = AlreadyApplied;
    }
}

internal sealed class ConsoleUi
{
    private static readonly string[] Brand =
    [
        "███╗   ██╗ ██████╗ ██╗   ██╗ █████╗ ██╗███████╗",
        "████╗  ██║██╔═══██╗██║   ██║██╔══██╗██║██╔════╝",
        "██╔██╗ ██║██║   ██║██║   ██║███████║██║███████╗",
        "██║╚██╗██║██║   ██║╚██╗ ██╔╝██╔══██║██║╚════██║",
        "██║ ╚████║╚██████╔╝ ╚████╔╝ ██║  ██║██║███████║",
        "╚═╝  ╚═══╝ ╚═════╝   ╚═══╝  ╚═╝  ╚═╝╚═╝╚══════╝"
    ];

    private static readonly string[] Boost =
    [
        "██████╗  ██████╗  ██████╗ ███████╗████████╗",
        "██╔══██╗██╔═══██╗██╔═══██╗██╔════╝╚══██╔══╝",
        "██████╔╝██║   ██║██║   ██║███████╗   ██║",
        "██╔══██╗██║   ██║██║   ██║╚════██║   ██║",
        "██████╔╝╚██████╔╝╚██████╔╝███████║   ██║",
        "╚═════╝  ╚═════╝  ╚═════╝ ╚══════╝   ╚═╝"
    ];

    private static readonly Color[] Gradient =
    [
        new(124, 58, 237), new(142, 69, 241), new(159, 80, 245),
        new(168, 85, 247), new(182, 113, 250), new(192, 132, 252)
    ];

    /// <summary>i18n keys of the terminal menu, in order; <see cref="GuiScreens"/> must cover each one (F39.3).</summary>
    internal static readonly string[] MenuKeys =
    [
        "menu.diagnostic", "menu.universal", "menu.hardware", "menu.games", "menu.guardian", "menu.schedules", "menu.benchmark", "menu.backups",
        "menu.network", "menu.repair", "menu.settings"
    ];

    private static string[] Menu => [.. MenuKeys.Select(key => Strings.T(key))];

    private readonly AppServices _app;
    private readonly Views _views;

    public ConsoleUi(AppServices app)
    {
        _app = app;
        _views = new Views(app, this);
    }

    private TweakEngine Engine => _app.Engine;
    private IActionLog Log => _app.Log;

    public static void DrawBanner()
    {
        AnsiConsole.WriteLine();
        if (AnsiConsole.Profile.Width >= 50)
        {
            for (var row = 0; row < Brand.Length; row++)
                AnsiConsole.Write(new Text("  " + Brand[row] + Environment.NewLine, new Style(Gradient[row], decoration: Decoration.Bold)));
            foreach (var row in Boost)
                AnsiConsole.Write(new Text("       " + row + Environment.NewLine, new Style(Color.White, decoration: Decoration.Bold)));
        }
        else
        {
            AnsiConsole.MarkupLine("[bold #A855F7]NOVAIS[/] [bold white]boost[/]");
        }

        AnsiConsole.Write(new Rule().RuleStyle("#A855F7"));
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e30ebc615ed3431c", ((object?)(Program.Version) ?? string.Empty)));
        AnsiConsole.Write(new Rule().RuleStyle("#A855F7"));
        AnsiConsole.WriteLine();
    }

    public void Run() => Run(() => Console.IsInputRedirected ? null : ReadChoice());

    internal void Run(Func<string?> choose)
    {
        while (true)
        {
            DrawMenu();
            var input = choose();
            if (input is null or "0")
                return;
            if (!int.TryParse(input, out var choice) || choice < 1 || choice > Menu.Length)
            {
                AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("menu.invalid", Menu.Length))}[/]");
                continue;
            }

            Log.Info($"Menu: {Menu[choice - 1]}.");
            AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(Menu[choice - 1])}[/]").RuleStyle("#7C3AED").LeftJustified());
            RunSafely(() =>
            {
                switch (choice)
                {
                    case 1: DiagnosticView.Run(_app); break;
                    case 2: ShowUniversal(); break;
                    case 3: _views.HardwareProfile(); break;
                    case 4: _views.Games(); break;
                    case 5: _views.Guardian(); break;
                    case 6: _views.Schedules(); break;
                    case 7: _views.Benchmark(); break;
                    case 8: ShowBackups(); break;
                    case 9: _views.Network(); break;
                    case 10: RepairView.Run(_app, this); break;
                    case 11: new SettingsView(_app).Run(); break;
                }
            });
            AnsiConsole.WriteLine();
        }
    }

    private static void DrawMenu()
    {
        if (AnsiConsole.Profile.Width >= 64)
        {
            var grid = new Grid().AddColumn().AddColumn();
            var rows = (Menu.Length + 1) / 2;
            for (var index = 0; index < rows; index++)
                grid.AddRow(Item(index + 1, Menu[index]), index + rows < Menu.Length ? Item(index + rows + 1, Menu[index + rows]) : "");
            AnsiConsole.Write(grid);
        }
        else
        {
            for (var index = 0; index < Menu.Length; index++)
                AnsiConsole.MarkupLine(Item(index + 1, Menu[index]));
        }
        AnsiConsole.MarkupLine(Item(0, Strings.T("menu.exit")));
    }

    private void ShowUniversal()
    {
        var coverage = _app.HardwareCoverage;
        if (_app.ManagedPc.BlockReason is { } managed)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(managed)}[/]");
        if (coverage.SafeOnly)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("hardware.safeOnly"))}[/]");
        AnsiConsole.MarkupLine(Item(1, global::NovaisBoost.Core.Strings.T("legacy.46651e45a5ba5da4")));
        if (!coverage.SafeOnly)
        {
            AnsiConsole.MarkupLine(Item(2, global::NovaisBoost.Core.Strings.T("legacy.b5f6c4d35de1cecd")));
            AnsiConsole.MarkupLine(Item(3, global::NovaisBoost.Core.Strings.T("legacy.da2629bdf8d78dc5")));
        }
        AnsiConsole.MarkupLine(Item(4, global::NovaisBoost.Core.Strings.T("legacy.7fe38120e9ed32ec")));
        AnsiConsole.MarkupLine(Item(0, "Voltar"));
        switch (ReadChoice())
        {
            case "1":
                ReviewAndApply(LevelTweaks(TweakLevel.Safe));
                break;
            case "2" when !coverage.SafeOnly:
                ReviewAndApply(LevelTweaks(TweakLevel.Competitive));
                break;
            case "3" when !coverage.SafeOnly:
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e6153d09d86270dc") +
                    global::NovaisBoost.Core.Strings.T("legacy.6eece6f98e93df2d"));
                if (Confirm(global::NovaisBoost.Core.Strings.T("legacy.55538dc76e5cf14e")))
                    ReviewAndApply(LevelTweaks(TweakLevel.Extreme));
                break;
            case "4":
                ShowIndividual();
                break;
        }
    }

    /// <summary>F39.1: simulates and shows the recommended level, then asks once (instead of the A/P/D review) before applying it.</summary>
    internal IReadOnlyList<BatchResult> ApplyRecommended(Func<string, bool> confirm)
    {
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var before = Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault);
        var scan = Simulate(LevelTweaks(GuidedSetup.RecommendedLevel));
        var pending = scan.Pending;
        DrawExclusions(scan);
        var alreadyApplied = scan.AlreadyApplied;
        if (alreadyApplied > 0)
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("guided.alreadyApplied", alreadyApplied))}[/]");
        if (pending.Count == 0)
        {
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("guided.nothingToDo"))}[/]");
            SaveRunReport(scan, [], startedAt, timer.Elapsed, before, level: GuidedSetup.RecommendedLevel);
            return [];
        }
        DrawPending(pending, AntiCheatWarnings(pending), _app.LocalEvidence, _app.CommunityEvidence);
        if (confirm(Strings.T("guided.applyAsk", pending.Count)))
        {
            var results = RunBatch(pending);
            SaveRunReport(scan, results, startedAt, timer.Elapsed, before, level: GuidedSetup.RecommendedLevel);
            return results;
        }
        Log.Info("Plano recomendado recusado no assistente.");
        SaveRunReport(scan, [], startedAt, timer.Elapsed, before, level: GuidedSetup.RecommendedLevel);
        return [];
    }

    private IReadOnlyList<TweakDefinition> LevelTweaks(TweakLevel level)
    {
        IReadOnlyList<TweakDefinition> all = [];
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).Start(global::NovaisBoost.Core.Strings.T("legacy.428031bc71597e02"), _ => all = _app.AllTweaks);
        // Per-machine tweaks for specific screens (DNS, startup apps) are offered there, not in the levels.
        // Experimental tweaks and tweaks that proved worse on this PC stay out of the levels.
        return TweakLevels.Select(all, _app.HardwareCoverage.Limit(level), _app.LocalEvidence, _app.CommunityEvidence);
    }

    /// <summary>Read-only preview of a level, used by the --simular command line option.</summary>
    public void Preview(TweakLevel level)
    {
        if (_app.HardwareCoverage.BlockReason(level) is { } reason)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(reason)}[/]");
        var scan = Simulate(LevelTweaks(level));
        var pending = scan.Pending;
        DrawExclusions(scan);
        var alreadyApplied = scan.AlreadyApplied;
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.acb716416a6822d1", ((object?)(alreadyApplied) ?? string.Empty)));
        if (pending.Count > 0)
            DrawPending(pending, AntiCheatWarnings(pending), _app.LocalEvidence, _app.CommunityEvidence);
        foreach (var (tweak, changes) in pending)
        {
            AnsiConsole.MarkupLine($"[bold]{Markup.Escape(tweak.DisplayName)}[/]");
            DrawPreview(changes);
        }
    }

    public object PreviewReport(TweakLevel level)
    {
        var coverage = _app.HardwareCoverage;
        var scan = CollectSimulation(TweakLevels.Select(_app.AllTweaks, coverage.Limit(level), _app.LocalEvidence, _app.CommunityEvidence));
        return ReadOnlyCommand.SimulationReport(level, scan, AntiCheatWarnings(scan.Pending), coverage);
    }

    /// <summary>Simulates the tweaks, lets the user review and deselect, then applies them as one batch.</summary>
    /// <returns>The batch results (empty when the user cancels or nothing is pending).</returns>
    public IReadOnlyList<BatchResult> ReviewAndApply(IEnumerable<TweakDefinition> candidates,
        IReadOnlyList<RunReportRepairResult>? repairScanResults = null, bool includeBatchAsRepairs = false,
        bool collectOpinion = true)
    {
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var before = Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault);
        var scan = Simulate(candidates);
        var pending = scan.Pending;
        var deselected = new List<TweakDefinition>();
        DrawExclusions(scan);
        var alreadyApplied = scan.AlreadyApplied;
        if (alreadyApplied > 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.86be355504e2e0ac", ((object?)(alreadyApplied) ?? string.Empty)));
        if (pending.Count == 0)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.538cb1e81bd9d9b1"));
            SaveRunReport(scan, [], startedAt, timer.Elapsed, before, deselected, repairScanResults, includeBatchAsRepairs, collectOpinion: false);
            return [];
        }

        var warnings = AntiCheatWarnings(pending);
        var evidence = _app.LocalEvidence;
        while (true)
        {
            DrawPending(pending, warnings, evidence, _app.CommunityEvidence);
            AnsiConsole.MarkupLine($"{Item("A", global::NovaisBoost.Core.Strings.T("legacy.d3bf00186e59bfd0"))}   {Item("P", "Personalizar (tirar itens)")}   {Item("D", "Ver detalhes")}   {Item(0, "Voltar")}");
            switch (ReadChoice()?.ToUpperInvariant())
            {
                case "A":
                    if (Confirm(global::NovaisBoost.Core.Strings.T("legacy.879e0bd8f4464829", ((object?)(pending.Count) ?? string.Empty))))
                    {
                        var results = RunBatch(pending);
                        SaveRunReport(scan, results, startedAt, timer.Elapsed, before, deselected, repairScanResults, includeBatchAsRepairs, collectOpinion: collectOpinion);
                        return results;
                    }
                    Log.Info("Aplicação em lote cancelada.");
                    SaveRunReport(scan, [], startedAt, timer.Elapsed, before, deselected, repairScanResults, includeBatchAsRepairs, collectOpinion: false);
                    return [];
                case "P":
                    AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.7955b898568f635f"));
                    var remove = (Console.ReadLine() ?? "").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
                        .Select(text => int.TryParse(text, out var number) ? number - 1 : -1)
                        .Where(index => index >= 0 && index < pending.Count).ToHashSet();
                    deselected.AddRange(pending.Where((_, index) => remove.Contains(index)).Select(item => item.Tweak));
                    pending = pending.Where((_, index) => !remove.Contains(index)).ToList();
                    if (pending.Count == 0)
                    {
                        SaveRunReport(scan, [], startedAt, timer.Elapsed, before, deselected, repairScanResults, includeBatchAsRepairs, collectOpinion: false);
                        return [];
                    }
                    break;
                case "D":
                    foreach (var (tweak, changes) in pending)
                    {
                        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(tweak.DisplayName)}[/] [grey]— {Markup.Escape(tweak.DisplayDescription)}[/]");
                        if (tweak.Source is { } source)
                            AnsiConsole.WriteLine(Strings.T("guides.source", source.AbsoluteUri));
                        DrawPreview(changes);
                    }
                    break;
                default:
                    SaveRunReport(scan, [], startedAt, timer.Elapsed, before, deselected, repairScanResults, includeBatchAsRepairs, collectOpinion: false);
                    return [];
            }
        }
    }

    private RunReportFileSet SaveRunReport(SimulationScan scan, IReadOnlyList<BatchResult> results,
        DateTimeOffset startedAt, TimeSpan elapsed, DiagnosticReport before,
        IReadOnlyList<TweakDefinition>? deselected = null,
        IReadOnlyList<RunReportRepairResult>? repairScanResults = null, bool includeBatchAsRepairs = false,
        TweakLevel? level = null, bool collectOpinion = true)
    {
        var timer = Stopwatch.StartNew();
        var after = results.Count == 0
            ? before
            : Core.Diagnostics.Evaluate(_app.Pc, DateOnly.FromDateTime(DateTime.Now), _app.Settings.PcOrDefault);
        elapsed += timer.Elapsed;
        var report = RunReportFactory.Create(_app, startedAt, elapsed,
            results.Count == 0 ? RunReportMode.Simulation : RunReportMode.Apply,
            level: level, before: before, after: after, scan: scan, results: results,
            userDeselected: deselected, repairs: repairScanResults, includeBatchAsRepairs: includeBatchAsRepairs);
        if (collectOpinion && RunReportOpinion.HasAppliedAdjustment(report))
            report = RunReportOpinion.Collect(report);
        var directory = Path.Combine(_app.DataDirectory, "relatorios");
        var files = RunReportFileStore.SaveForApp(report: report, app: _app, preferredDirectory: directory,
            fallbackDirectory: DiagnosticHistoryStore.UserReportsDirectory);
        RunReportFileStore.ShowSavedAndOfferBeta(_app, files);
        return files;
    }

    private SimulationScan Simulate(IEnumerable<TweakDefinition> candidates) =>
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(new Color(168, 85, 247)))
            .Start(global::NovaisBoost.Core.Strings.T("legacy.29a8d9b67c670cef"), _ => CollectSimulation(candidates));

    internal SimulationScan CollectSimulation(IEnumerable<TweakDefinition> candidates,
        IEnumerable<TweakPlanExclusion>? plannedExclusions = null)
    {
        var ordered = candidates.OrderBy(tweak => tweak.Level).ThenBy(tweak => tweak.Category, StringComparer.CurrentCulture)
            .ThenBy(tweak => tweak.DisplayName, StringComparer.CurrentCulture).ToArray();
        var pending = new List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)>();
        var skipped = new List<(TweakDefinition Tweak, string Reason)>();
        var excluded = plannedExclusions?.ToList() ?? [];
        var alreadySet = new List<TweakOutcome>();
        var alreadyApplied = 0;
        var avoided = _app.AvoidedTweaks;

        foreach (var tweak in ordered)
        {
            if (avoided.Contains(tweak.Id))
            {
                var skippedReason = global::NovaisBoost.Core.Strings.T("legacy.09aeeb32cc207e43");
                skipped.Add((tweak, skippedReason));
                excluded.Add(new(tweak, new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped,
                    TweakOutcomeReason.UserDeselected, Error: skippedReason)));
                continue;
            }
            if (Engine.CheckCompatibility(tweak) is { } reason)
            {
                skipped.Add((tweak, reason));
                var reasonType = _app.ManagedPc.IsManaged
                    ? TweakOutcomeReason.ManagedPc
                    : tweak.Compat.Os is { } os && Compatibility.CheckOs(os, _app.Pc.Os.Build, _app.Pc.Os.Caption) is not null
                        ? TweakOutcomeReason.WindowsVersion
                        : TweakOutcomeReason.Hardware;
                excluded.Add(new(tweak, new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped, reasonType, Error: reason)));
                continue;
            }
            try
            {
                var changes = Engine.Detect(tweak);
                if (changes.Count == 0)
                {
                    alreadyApplied++;
                    alreadySet.Add(new(tweak.Id, TweakOutcomeStatus.AlreadySet));
                }
                else
                    pending.Add((tweak, changes));
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                Log.Warning($"Simulação de {tweak.Id} falhou: {error.Message}");
                skipped.Add((tweak, error.Message));
                excluded.Add(new(tweak, new TweakOutcome(tweak.Id, TweakOutcomeStatus.Skipped,
                    TweakOutcomeReason.Unreadable, Error: error.Message)));
            }
        }
        return new SimulationScan(pending, skipped, alreadyApplied, excluded, alreadySet);
    }

    private IReadOnlyList<BatchResult> RunBatch(List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> pending)
    {
        var reviewed = pending.ToDictionary(item => item.Tweak.Id, item => item.Changes);
        IReadOnlyList<BatchResult> results = [];
        AnsiConsole.Progress().Columns(new TaskDescriptionColumn(), new ProgressBarColumn().CompletedStyle(new Style(new Color(168, 85, 247))), new PercentageColumn())
            .Start(context =>
            {
                var task = context.AddTask(global::NovaisBoost.Core.Strings.T("legacy.d1095de4e5e27af4"), maxValue: pending.Count);
                var started = false;
                results = Engine.ApplyBatch(pending.Select(item => item.Tweak).ToArray(), reviewed, tweak =>
                {
                    if (started)
                        task.Increment(1);
                    started = true;
                    task.Description = Markup.Escape(tweak.DisplayName);
                });
                task.Value = task.MaxValue;
                task.Description = "Concluído";
            });

        var ok = results.Where(result => result.Error is null).ToArray();
        var failed = results.Where(result => result.Error is not null).ToArray();
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.f8dc226e560bbb21", ((object?)(ok.Length) ?? string.Empty), ((object?)((failed.Length > 0 ? $" · [bold red]{failed.Length} falharam (e foram desfeitos)[/]" : "")) ?? string.Empty)));
        foreach (var result in results)
            if (result.Outcome is { } outcome)
                AnsiConsole.MarkupLine($"  {Markup.Escape(result.Tweak.DisplayName)}: {TweakOutcomeText.Status(outcome.Status)}");
        foreach (var failure in failed)
            AnsiConsole.MarkupLine($"  [red]✗[/] {Markup.Escape(failure.Tweak.DisplayName)}: [grey]{Markup.Escape(failure.Error!)}[/]");
        if (ok.Any(result => result.Tweak.RequiresReboot))
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.60fc6bfa65f52fdb"));
            try
            {
                BootProtection.Arm(_app, _app.Owner);
                AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e64079a90de603de"));
            }
            catch (Exception error) when (error is System.ComponentModel.Win32Exception or IOException or UnauthorizedAccessException)
            {
                Log.Warning($"Não foi possível armar a proteção depois do reinício: {error.Message}");
            }
        }
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.01f943c9db0d60eb"));
        _app.Refresh();
        return results;
    }

    /// <summary>Tweak id → warning, for tweaks whose "compat.antiCheat" matches a game installed on this PC.</summary>
    internal Dictionary<string, string> AntiCheatWarnings(List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> pending)
    {
        var warnings = new Dictionary<string, string>(StringComparer.Ordinal);
        if (!pending.Any(item => item.Tweak.Id == "vbs-off" || item.Tweak.Compat.AntiCheat.Length > 0))
            return warnings;
        foreach (var (tweak, _) in pending)
            if (AntiCheatCatalog.Embedded.TweakWarning(tweak, _app.Games) is { } warning)
                warnings[tweak.Id] = warning;
        return warnings;
    }

    private static void DrawPending(List<(TweakDefinition Tweak, IReadOnlyList<SettingChange> Changes)> pending,
        Dictionary<string, string> warnings, LocalEvidence evidence, IReadOnlyDictionary<string, CommunityEvidence> community)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(new Color(124, 58, 237))
            .AddColumn(new TableColumn("#").RightAligned()).AddColumn("Nível").AddColumn("Categoria").AddColumn("Ajuste")
            .AddColumn(new TableColumn("Alterações").RightAligned()).AddColumn("Reinício");
        for (var index = 0; index < pending.Count; index++)
        {
            var (tweak, changes) = pending[index];
            table.AddRow(
                (index + 1).ToString(CultureInfo.InvariantCulture),
                tweak.Level switch { TweakLevel.Safe => "[green]1[/]", TweakLevel.Competitive => "[yellow]2[/]", _ => "[red]3[/]" },
                Markup.Escape(tweak.Category),
                $"{Markup.Escape(tweak.DisplayName)}\n[grey]Risco: {Markup.Escape(tweak.DisplayRisk)}[/]" +
                    EvidenceNote(tweak, evidence, community) +
                    (warnings.ContainsKey(tweak.Id) ? global::NovaisBoost.Core.Strings.T("legacy.c7e6e3b0288ba6f5") : ""),
                changes.Count.ToString(CultureInfo.InvariantCulture),
                tweak.RequiresReboot ? "[yellow]sim[/]" : "não");
        }
        AnsiConsole.Write(table);
        foreach (var (tweak, _) in pending)
            if (warnings.TryGetValue(tweak.Id, out var warning))
                AnsiConsole.MarkupLine($"[bold yellow]⚠ {Markup.Escape(tweak.DisplayName)}:[/] [yellow]{Markup.Escape(warning)}[/]");
    }

    /// <summary>Review line about how the effect is known: measured here, measured worse here, or not proven.</summary>
    private static string EvidenceNote(TweakDefinition tweak, LocalEvidence evidence, IReadOnlyDictionary<string, CommunityEvidence> community) =>
        LocalNote(tweak, evidence) + (community.GetValueOrDefault(tweak.Id) is { } shared
            ? $"\n[{(Community.IsProven(shared) ? "green" : Community.IsProvenWorse(shared) ? "red" : "grey")}]{Markup.Escape(Community.Describe(shared))}[/]"
            : "");

    private static string LocalNote(TweakDefinition tweak, LocalEvidence evidence) => evidence.Latest(tweak.Id) switch
    {
        { Verdict: Verdict.RealGain } entry => $"\n[green]Medido neste PC: {entry.OnePercentLowChange:+0.0;-0.0}% no 1% low ({Markup.Escape(entry.Game)})[/]",
        { Verdict: Verdict.Worse } entry => $"\n[red]Piorou neste PC: {entry.OnePercentLowChange:+0.0;-0.0}% no 1% low ({Markup.Escape(entry.Game)})[/]",
        not null when !tweak.IsProven => global::NovaisBoost.Core.Strings.T("legacy.7664d6e986a39096"),
        _ when !tweak.IsProven => global::NovaisBoost.Core.Strings.T("legacy.d842770674194fca"),
        _ => ""
    };

    private static void DrawExclusions(SimulationScan scan)
    {
        var details = scan.Skipped.ToDictionary(item => item.Tweak.Id, item => item.Reason, StringComparer.Ordinal);
        foreach (var exclusion in scan.Excluded)
        {
            var reason = TweakOutcomeText.Reason(exclusion.Outcome.Reason ?? TweakOutcomeReason.Unreadable);
            var detail = exclusion.Outcome.Error ?? details.GetValueOrDefault(exclusion.Tweak.Id);
            if (!string.IsNullOrWhiteSpace(detail))
                reason += $": {detail}";
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("optimization.excluded",
                Markup.Escape(exclusion.Tweak.DisplayName), Markup.Escape(reason)));
        }
    }

    private void ShowIndividual()
    {
        var tweaks = _app.AllTweaks.OrderBy(tweak => tweak.Level).ThenBy(tweak => tweak.Category, StringComparer.CurrentCulture).ToArray();
        for (var index = 0; index < tweaks.Length; index++)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.87fce8a054b3bf92", ((object?)(Item(index + 1, tweaks[index].DisplayName)) ?? string.Empty), ((object?)(Markup.Escape(tweaks[index].Category)) ?? string.Empty), ((object?)((int)tweaks[index].Level + 1) ?? string.Empty)) +
                (_app.LocalEvidence.Latest(tweaks[index].Id)?.Verdict == Verdict.RealGain ? " [green]medido neste PC[/]"
                    : tweaks[index].IsProven ? "" : global::NovaisBoost.Core.Strings.T("legacy.62ba7182cfc33598")));
        if (tweaks.Any(tweak => !tweak.IsProven))
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.eb042f9daeeffb31"));
        AnsiConsole.MarkupLine(Item(0, "Voltar"));
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.be2130ca058b9890"));
        var chosen = (Console.ReadLine() ?? "").Split([' ', ',', ';'], StringSplitOptions.RemoveEmptyEntries)
            .Select(text => int.TryParse(text, out var number) ? number - 1 : -1)
            .Where(index => index >= 0 && index < tweaks.Length).Distinct().Select(index => tweaks[index]).ToArray();
        if (chosen.Length > 0)
            ReviewAndApply(chosen);
    }

    internal void ShowBackups()
    {
        var active = _app.Snapshots.GetActive();
        if (active is null)
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.44a77f420f9fe419"));
            AnsiConsole.MarkupLine($"{Item(2, "Desinstalar o NOVAIS boost")}   {Item(0, "Voltar")}");
            if (ReadChoice() == "2")
                Uninstaller.Run(_app, Confirm);
            return;
        }

        AnsiConsole.WriteLine(global::NovaisBoost.Core.Strings.T("legacy.2b35cdd926a43909", ((object?)(active.Path) ?? string.Empty)));
        AnsiConsole.WriteLine(global::NovaisBoost.Core.Strings.T("legacy.7fd9d00d86518b84", ((object?)(string.Join(", ", active.TweakIds)) ?? string.Empty), ((object?)(active.RestorePointNumber) ?? string.Empty)));
        if (active.Pending)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.abba140a6db7f156"));
        AnsiConsole.MarkupLine(Item(1, global::NovaisBoost.Core.Strings.T("legacy.0ef4a7556bd8c832")));
        AnsiConsole.MarkupLine(Item(2, global::NovaisBoost.Core.Strings.T("legacy.43db6cba3088d679")));
        AnsiConsole.MarkupLine(Item(0, "Voltar"));
        var choice = ReadChoice();
        if (choice == "2")
        {
            Uninstaller.Run(_app, Confirm);
            return;
        }
        if (choice != "1")
            return;

        var changes = Engine.RevertAll();
        DrawPreview(changes);
        if (!Confirm(global::NovaisBoost.Core.Strings.T("legacy.e74987c977dcb446")))
        {
            Log.Info("Reversão cancelada.");
            return;
        }
        Engine.RevertAll(dryRun: false, reviewedChanges: changes);
        _app.Refresh();
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.e2a362f753450a43"));
    }

    private void RunSafely(Action operation)
    {
        try
        {
            operation();
        }
        catch (SystemProtectionDisabledException error)
        {
            Log.Warning(error.Message);
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(error.Message)}[/]");
            if (!Confirm(global::NovaisBoost.Core.Strings.T("legacy.9e839673faa145fb")))
                return;

            try
            {
                var path = Path.Combine(Environment.SystemDirectory, "SystemPropertiesProtection.exe");
                using var settings = Process.Start(new ProcessStartInfo(path) { UseShellExecute = true });
                Log.Info("Configuração da Proteção do Sistema aberta.");
            }
            catch (Exception launchError)
            {
                ShowError(launchError);
            }
        }
        catch (Exception error)
        {
            ShowError(error);
        }
    }

    private void ShowError(Exception error)
    {
        Log.Error(error.ToString());
        AnsiConsole.MarkupLine($"[red]{Markup.Escape(error.Message)}[/]");
    }

    internal static void DrawPreview(IReadOnlyList<SettingChange> changes)
    {
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.187ae0a5c2023bb5"));
        if (changes.Count == 0)
            AnsiConsole.WriteLine(global::NovaisBoost.Core.Strings.T("legacy.a5e6e3af4d0b1c1d"));
        foreach (var change in changes)
            AnsiConsole.MarkupLine($"  {Markup.Escape(change.Target)}\n  [grey]{Markup.Escape(change.Current)}[/] → [#C084FC]{Markup.Escape(change.Expected)}[/]");
    }

    public static string Item(int index, string name) => Item(index.ToString(CultureInfo.InvariantCulture), name);

    public static string Item(string key, string name) => $"[bold #C084FC][[{key}]][/] {Markup.Escape(name)}";

    public static string? ReadChoice()
    {
        AnsiConsole.Write(global::NovaisBoost.Core.Strings.T("legacy.72d2709d683d6681"));
        return Console.ReadLine()?.Trim();
    }

    public static bool Confirm(string question)
    {
        AnsiConsole.Write($"{question} [s/N] ");
        var answer = Console.ReadLine()?.Trim();
        return string.Equals(answer, "s", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(answer, "sim", StringComparison.OrdinalIgnoreCase);
    }
}
