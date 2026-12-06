using System.Globalization;
using System.Text.Json;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class DiagnosticView
{
    public static DiagnosticReport Run(AppServices app) => Run(app, Console.IsInputRedirected,
        duration => CpuLoadTest.Run(duration));

    internal static DiagnosticReport Run(AppServices app, bool redirected, Func<TimeSpan, CpuLoadSample> measureCpu)
    {
        var report = Run(() =>
        {
            app.Refresh();
            return app.Pc;
        }, app.Log, Path.Combine(app.DataDirectory, "reports"), app.Settings.PcOrDefault,
            communityEstimateProvider: pc => CommunityGains(app, pc),
            localMeasurementProvider: _ => ProblemsFound.LocalMeasurements(app.LocalEvidence));
        if (app.Profiles.Count > 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.c5da09b6cfe02007", ((object?)(Markup.Escape(string.Join(", ", app.Profiles.Select(profile => Strings.T(profile.Name))))) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.894dbe8879bea90a"));
        if (!redirected &&
            ConsoleUi.Confirm(global::NovaisBoost.Core.Strings.T("legacy.345c89710ca91e0d")))
            CpuLoad(app.Log, measureCpu);
        return report;
    }

    /// <summary>Optional 13.8 check: does the CPU hold its clocks with every core busy?</summary>
    private static void CpuLoad(IActionLog log, Func<TimeSpan, CpuLoadSample> measureCpu)
    {
        CpuLoadSample sample = null!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(new Color(168, 85, 247)))
            .Start(global::NovaisBoost.Core.Strings.T("legacy.f79f0b1298c55f77"), _ => sample = measureCpu(TimeSpan.FromSeconds(20)));
        log.Info($"Teste de CPU sob carga: desempenho {sample.PerformancePercent:0}%, limite mínimo {sample.MinimumPerformanceLimitPercent:0}%.");
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.a714c7f66c02f306", ((object?)(sample.PerformancePercent) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.5da406102630ae66", ((object?)(sample.MinimumPerformanceLimitPercent) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.31181a41c623760b", ((object?)(sample.MaximumFrequencyPercent) ?? string.Empty)));
        var findings = CpuLoadRules.Evaluate(sample);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.4d6f785726d3f631"));
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Recommendation)}");
    }

    public static DiagnosticReport Run(Func<HardwareSnapshot> capture, IActionLog log, string? reportDirectory, PcSettings? user = null,
        string? historyDirectory = null, IReadOnlyList<CommunityGainEstimate>? communityEstimates = null,
        Func<HardwareSnapshot, IReadOnlyList<CommunityGainEstimate>>? communityEstimateProvider = null,
        IReadOnlyDictionary<string, GainIndexResult>? localMeasurements = null,
        Func<HardwareSnapshot, IReadOnlyDictionary<string, GainIndexResult>>? localMeasurementProvider = null)
    {
        HardwareSnapshot pc = null!;
        AnsiConsole.Status().Spinner(Spinner.Known.Dots).SpinnerStyle(new Style(new Color(168, 85, 247)))
            .Start("Analisando o PC...", _ => pc = capture());
        var report = Evaluate(pc, log, user, historyDirectory ?? reportDirectory);
        var estimates = communityEstimateProvider?.Invoke(pc) ?? communityEstimates;
        var measurements = localMeasurementProvider?.Invoke(pc) ?? localMeasurements;
        var problems = ProblemsFound.Build(report, measurements, estimates);

        DrawHardware(pc);
        if (pc.Coverage.SafeOnly)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("hardware.safeOnly"))}[/]");
        if (pc.Os.FormFactorOverrideIgnored)
            HardwareCard.DrawOverrideWarning();
        DrawScore(report);
        if (report.Changes is { } changes)
            DrawChanges(changes);
        DrawFindings(problems);
        DrawProcesses(pc);

        if (pc.ProbeErrors.Count > 0)
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.24a8279a735a086a", ((object?)(Markup.Escape(string.Join("; ", pc.ProbeErrors))) ?? string.Empty)));
        if (reportDirectory is not null)
            Save(pc, report, problems, reportDirectory, log);
        return report;
    }

    internal static DiagnosticReport Evaluate(HardwareSnapshot pc, IActionLog log, PcSettings? user = null, string? historyDirectory = null)
    {
        var report = Core.Diagnostics.Evaluate(pc, DateOnly.FromDateTime(DateTime.Now), user);
        log.Info($"Diagnóstico concluído: nota {report.Score}, {report.Findings.Count} ponto(s) de atenção.");
        return historyDirectory is null ? report : DiagnosticHistoryStore.Record(historyDirectory, pc.CapturedAt, report, log);
    }

    /// <summary>F39.6: writes the shareable page next to the history and prints where it went.</summary>
    internal static string SaveHtml(DiagnosticReport report, HardwareSnapshot pc, string directory, DateTimeOffset? now = null,
        IReadOnlyList<CommunityGainEstimate>? communityEstimates = null,
        IReadOnlyDictionary<string, GainIndexResult>? localMeasurements = null)
    {
        var when = now ?? DateTimeOffset.Now;
        var lines = new List<string>();
        if (pc.Cpu is { } cpu)
            lines.Add($"CPU: {cpu.Name}");
        lines.AddRange(pc.Gpus.Select(gpu => $"GPU: {gpu.Name}"));
        if (pc.Memory is { } memory)
            lines.Add($"RAM: {Math.Round(memory.TotalBytes / 1_073_741_824d)} GB");
        lines.Add($"Windows: {pc.Os.Caption} {pc.Os.DisplayVersion} (build {pc.Os.Build})");
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, DiagnosticHtml.FileName(when));
        File.WriteAllText(path, DiagnosticHtml.Html(report, lines, Program.Version, when,
            ProblemsFound.Build(report, localMeasurements, communityEstimates)));
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("cli.htmlSaved", path))}[/]");
        return path;
    }

    internal static void DrawChanges(HealthScoreDiff changes)
    {
        AnsiConsole.WriteLine(Strings.T("history.summary", changes.PreviousScore, changes.CurrentScore, changes.ScoreDelta));
        foreach (var finding in changes.Added)
            AnsiConsole.WriteLine(Strings.T("history.added", finding.Title));
        foreach (var finding in changes.Removed)
            AnsiConsole.WriteLine(Strings.T("history.removed", finding.Title));
        foreach (var change in changes.Changed)
            AnsiConsole.WriteLine(Strings.T("history.changed", change.Before.Title, change.Before.Severity, change.After.Title, change.After.Severity));
    }

    private static void DrawHardware(HardwareSnapshot pc)
    {
        var grid = new Grid().AddColumn(new GridColumn().NoWrap()).AddColumn();
        void Row(string label, string? value) => grid.AddRow($"[#C084FC]{label}[/]", Markup.Escape(value ?? "Indisponível"));

        Row("Windows", $"{pc.Os.Caption} {pc.Os.DisplayVersion} · build {pc.Os.Build}");
        Row(Strings.T("formFactor.label"), HardwareCard.FormatFormFactor(pc.Os.FormFactor, pc.Os.FormFactorSource));
        Row("CPU", pc.Cpu is { } cpu ? global::NovaisBoost.Core.Strings.T("legacy.b6a8a58fa43723bb", ((object?)(cpu.Name) ?? string.Empty), ((object?)(cpu.Cores) ?? string.Empty), ((object?)(cpu.Threads) ?? string.Empty)) : null);
        if (pc.Cpu?.Classification is { } classification)
            Row(Strings.T("profile.cpu.family"), $"{classification.Family} · {classification.Source.Host}");
        foreach (var gpu in pc.Gpus)
            Row(gpu.IsIntegrated ? "GPU integrada" : "GPU", string.Join(" · ", new[]
            {
                gpu.Name,
                gpu.PciId is { } id ? $"PCI {id}" : null,
                gpu.Classification is { } family ? $"{family.Family} ({family.Source.Host})" : null,
                gpu.VramBytes is { } vram ? Core.Diagnostics.Gb(vram) : null,
                gpu.DriverVersion is { } version ? $"driver {version}" : null,
                gpu.ResizableBar switch { true => "ReBAR ligado", false => "ReBAR desligado", _ => null },
                gpu.IsDiscrete && gpu.Pcie is { } link ? global::NovaisBoost.Core.Strings.T("legacy.c9d51332d05c4010", ((object?)(link.CurrentGeneration) ?? string.Empty), ((object?)(link.CurrentWidth) ?? string.Empty), ((object?)(link.MaxGeneration) ?? string.Empty), ((object?)(link.MaxWidth) ?? string.Empty)) : null,
                gpu.Sensors is { } sensors ? $"{sensors.TemperatureC} °C" : null
            }.OfType<string>()));
        if (pc.Memory is { } memory)
        {
            var modules = memory.Modules.GroupBy(module => (module.CapacityBytes, module.Kind, module.RatedMts, module.ConfiguredMts))
                .Select(group => $"{group.Count()}× {Core.Diagnostics.Gb(group.Key.CapacityBytes)} {group.Key.Kind.ToString().ToUpperInvariant()} " +
                    $"{group.Key.ConfiguredMts} MT/s" + (group.Key.RatedMts > group.Key.ConfiguredMts ? $" (nominal {group.Key.RatedMts})" : ""));
            var parts = new[] { Core.Diagnostics.Gb(memory.TotalBytes), memory.UsedPercent is { } used ? global::NovaisBoost.Core.Strings.T("legacy.944c8788cbfeda4e", ((object?)(used) ?? string.Empty)) : null,
                memory.Modules.Count > 0 ? string.Join(", ", modules) : null, memory.ModuleSource };
            Row("RAM", string.Join(" · ", parts.OfType<string>()));
        }
        Row("Placa-mãe", pc.Board is { } board
            ? $"{board.Manufacturer} {board.Product} · BIOS {board.BiosVersion}{(board.BiosDate is { } date ? $" ({date:dd/MM/yyyy})" : "")}" : null);
        foreach (var disk in pc.Disks)
        {
            var health = pc.Deep?.Reliability?.FirstOrDefault(item => item.Name == disk.Name);
            Row(disk.IsSystem ? "Disco (sistema)" : "Disco", string.Join(" · ", new[]
            {
                $"{disk.Name} · {disk.Bus} {disk.Media} · {Core.Diagnostics.Gb(disk.SizeBytes)}",
                health?.TemperatureC is { } temperature ? $"{temperature} °C" : null,
                health?.Wear is { } wear ? global::NovaisBoost.Core.Strings.T("legacy.e51cc3df9fa5ce2e", ((object?)(wear) ?? string.Empty)) : null,
                health?.PowerOnHours is { } hours ? $"{hours:N0} h ligado" : null
            }.OfType<string>()));
        }
        if (pc.Deep?.BypassIo is { } bypass)
            Row("BypassIO", bypass);
        foreach (var volume in pc.Volumes)
            Row($"Unidade {volume.Letter}", global::NovaisBoost.Core.Strings.T("legacy.1b9ac73a823b3de7", ((object?)(Core.Diagnostics.Gb(volume.FreeBytes)) ?? string.Empty), ((object?)(Core.Diagnostics.Gb(volume.TotalBytes)) ?? string.Empty), ((object?)(volume.FreePercent) ?? string.Empty)));
        foreach (var display in pc.Displays)
            Row("Monitor", global::NovaisBoost.Core.Strings.T("legacy.72a8b2284b268b9a", ((object?)(display.Name) ?? string.Empty), ((object?)(display.Width) ?? string.Empty), ((object?)(display.Height) ?? string.Empty), ((object?)(display.CurrentHz) ?? string.Empty), ((object?)(display.MaxHz) ?? string.Empty)) +
                display.Connection switch
                {
                    DisplayConnection.Hdmi => " · HDMI", DisplayConnection.DisplayPort => " · DisplayPort", DisplayConnection.Dvi => " · DVI",
                    DisplayConnection.Internal => global::NovaisBoost.Core.Strings.T("legacy.a530a5f9177f54d1"), _ => ""
                });
        foreach (var network in pc.Networks.Where(network => network.Connected))
            Row("Rede", $"{network.Name} · {(network.Wired ? "cabo" : "Wi-Fi")} · {network.LinkBitsPerSecond / 1_000_000} Mbps");
        Row("Energia", pc.PowerPlan?.Name);
        if (pc.Deep?.Notebook is { } notebook)
        {
            Row(Strings.T("notebook.power.label"), notebook.PowerSource switch
            {
                PowerSource.Ac => Strings.T("notebook.power.ac"), PowerSource.Battery => Strings.T("notebook.power.battery"), _ => Strings.T("notebook.power.unknown")
            });
            if (notebook.Battery is { } battery)
                Row(Strings.T("notebook.battery.label"), string.Join(" · ", new[]
                {
                    battery.ChargePercent is { } charge ? $"{charge}%" : null,
                    battery.WearPercent is { } wear ? $"desgaste {wear:0}%" : null,
                    battery.CycleCount is { } cycles ? $"{cycles:N0} ciclos" : null,
                    battery.EstimatedRuntimeMinutes is { } runtime ? $"~{runtime} min" : null
                }.OfType<string>()));
            if (notebook.Graphics is { } graphics && graphics.IsHybrid)
                Row(Strings.T("notebook.graphics.label"), Strings.T("notebook.graphics.value", graphics.InternalDisplay, graphics.Source));
            if (notebook.ManufacturerMode is { } mode)
                Row(Strings.T("notebook.manufacturer.label"), mode.Recommendation);
        }

        AnsiConsole.Write(new Panel(grid).Header(global::NovaisBoost.Core.Strings.T("legacy.5122cb3af8d81305")).Border(BoxBorder.Rounded).BorderColor(new Color(124, 58, 237)));
    }

    private static void DrawScore(DiagnosticReport report)
    {
        var color = report.Score >= 80 ? "green" : report.Score >= 60 ? "yellow" : "red";
        const int width = 40;
        var filled = (int)Math.Round(report.Score / 100d * width);
        AnsiConsole.WriteLine();
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.967f367e5569eb0d", ((object?)(color) ?? string.Empty), ((object?)(report.Score) ?? string.Empty), ((object?)(Markup.Escape(Accessibility.Mark(Accessibility.ScoreBand(report.Score)))) ?? string.Empty)));
        AnsiConsole.MarkupLine($"  [{color}]{new string('█', filled)}[/][grey]{new string('░', width - filled)}[/]");
        if (report.Categories.Count > 0)
            AnsiConsole.MarkupLine("  [grey]Pontos perdidos: " + Markup.Escape(string.Join(" · ", report.Categories
                .OrderByDescending(pair => pair.Value).Select(pair => $"{Category(pair.Key)} -{pair.Value}" +
                    (pair.Value >= Core.Diagnostics.CategoryCaps[pair.Key] ? " (teto)" : "")))) + "[/]");
        AnsiConsole.WriteLine();
    }

    private static string Category(FindingCategory category) => category switch
    {
        FindingCategory.Stability => "estabilidade",
        FindingCategory.Memory => "memória",
        FindingCategory.Graphics => "vídeo",
        FindingCategory.Storage => "armazenamento",
        FindingCategory.Display => "monitor",
        FindingCategory.Power => "energia",
        FindingCategory.Network => "rede",
        FindingCategory.Software => "programas",
        FindingCategory.Audio => Strings.T("diagnostic.category.audio"),
        _ => "Windows"
    };

    internal static IReadOnlyList<CommunityGainEstimate> CommunityGains(AppServices app, HardwareSnapshot? snapshot = null)
    {
        var pc = snapshot ?? app.Pc;
        var gpu = pc.Gpus.FirstOrDefault(item => item.IsDiscrete) ?? (pc.Gpus.Count > 0 ? pc.Gpus[0] : null);
        return Community.ExpectedGains(app.CommunityClassEvidence, pc.Cpu?.Name, gpu?.Name);
    }

    private static void DrawFindings(ProblemsFoundReport report)
    {
        if (report.Items.Count == 0)
            AnsiConsole.MarkupLine(Markup.Escape(report.EmptyText));

        var table = new Table().Title(Markup.Escape(report.Title)).Border(TableBorder.Rounded).BorderColor(Color.Grey)
            .AddColumn(new TableColumn("").NoWrap())
            .AddColumn(Strings.T("problems.problemColumn"))
            .AddColumn(Strings.T("problems.impactColumn"))
            .AddColumn(Strings.T("problems.actionColumn"))
            .AddColumn(Strings.T("problems.gainColumn"));
        foreach (var item in report.Items)
        {
            var badge = item.Severity switch
            {
                Severity.Critical => global::NovaisBoost.Core.Strings.T("legacy.ee23b2c4635c041f"),
                Severity.Warning => global::NovaisBoost.Core.Strings.T("legacy.f72682018b4170b1"),
                _ => "[bold blue]INFO[/]"
            };
            table.AddRow(new Markup(badge),
                new Markup($"[bold]{Markup.Escape(item.Title)}[/]\n[grey]{Markup.Escape(item.Detail)}[/]"),
                new Markup(Markup.Escape(item.EstimatedImpactText)),
                new Markup(Markup.Escape(item.Action)),
                new Markup(Markup.Escape(item.GainText)));
        }
        AnsiConsole.Write(table);
        if (report.CommunityEstimates.Count > 0)
        {
            AnsiConsole.MarkupLine($"[bold]{Markup.Escape(report.CommunityTitle)}[/]");
            foreach (var estimate in report.CommunityEstimates)
                AnsiConsole.WriteLine(ProblemsFound.CollectiveLabel(estimate));
        }
    }

    private static void DrawProcesses(HardwareSnapshot pc)
    {
        if (pc.TopProcesses.Count == 0)
            return;
        var table = new Table().Border(TableBorder.Simple).Title(global::NovaisBoost.Core.Strings.T("legacy.320c4cb967b2e7db"))
            .AddColumn("Processo").AddColumn(new TableColumn("Instâncias").RightAligned()).AddColumn(new TableColumn("RAM").RightAligned());
        foreach (var process in pc.TopProcesses)
            table.AddRow(Markup.Escape(process.Name), process.Instances.ToString(CultureInfo.InvariantCulture), Core.Diagnostics.Gb(process.WorkingSetBytes));
        AnsiConsole.Write(table);
    }

    /// <summary>F34.9: every native reading of the snapshot with its source, in catalog order.</summary>
    internal static IReadOnlyList<Core.Telemetry.TelemetryRow> Telemetry(HardwareSnapshot pc) =>
        Core.Telemetry.TelemetryReport.Rows(Core.Telemetry.ExistingMetrics.Hardware(pc,
            System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString()));

    private static void Save(HardwareSnapshot pc, DiagnosticReport report, ProblemsFoundReport problems,
        string directory, IActionLog log)
    {
        try
        {
            Directory.CreateDirectory(directory);
            var path = Path.Combine(directory, $"diagnostico-{DateTime.Now:yyyyMMdd-HHmmss}.json");
            File.WriteAllText(path, JsonSerializer.Serialize(new { pc, report, problemsFound = problems, telemetry = Telemetry(pc) }, ReportStore.Json));
            log.Info($"Relatório de diagnóstico salvo em {path}.");
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.df98cd238ba65515", ((object?)(Markup.Escape(path)) ?? string.Empty)));
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Warning($"Falha ao salvar o relatório: {error.Message}");
        }
    }
}

internal sealed class NullLog : IActionLog
{
    public void Info(string message) { }
    public void Warning(string message) { }
    public void Error(string message) { }
}
