using System.Globalization;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>F34.6: "--metricas" lists every metric of data/metrics.json with its state, collector and source.</summary>
internal static class MetricsView
{
    internal static readonly string[] Areas = ["frames", "latency", "cpu", "gpu", "memory", "storage", "system", "network", "audio", "energy", "display", "streaming"];

    internal static object Report(MetricCatalog catalog) => new
    {
        coverage = new
        {
            catalog.Coverage.Native,
            catalog.Coverage.Bridge,
            catalog.Coverage.Declared,
            catalog.Coverage.Total,
            percent = Percent(catalog.Coverage)
        },
        areas = Areas.Select(area => new { area, coverage = MetricCoverage.Count(catalog.Entries.Where(metric => metric.Area == area).Select(metric => metric.State)) }),
        metrics = catalog.Entries.Select(metric => new
        {
            metric.Id,
            metric.Area,
            name = Strings.T(metric.Name),
            metric.Unit,
            metric.State,
            metric.Collector,
            metric.Source,
            sourceText = metric.DisplaySource,
            metric.Phase,
            reason = metric.State == MetricState.Declared && metric.DeclaredReason is { } reason ? Strings.T(reason) : null
        })
    };

    internal static void Draw(MetricCatalog catalog)
    {
        AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(Strings.T("metrics.title"))}[/]").RuleStyle("purple").LeftJustified());
        var summary = new Table().Border(TableBorder.Rounded).BorderColor(Color.Purple)
            .AddColumn(Strings.T("metrics.area")).AddColumn(new TableColumn("native").RightAligned())
            .AddColumn(new TableColumn("bridge").RightAligned()).AddColumn(new TableColumn("declared").RightAligned())
            .AddColumn(new TableColumn(Strings.T("metrics.coverage")).RightAligned());
        foreach (var area in Areas)
        {
            var coverage = MetricCoverage.Count(catalog.Entries.Where(metric => metric.Area == area).Select(metric => metric.State));
            summary.AddRow(Markup.Escape(Strings.T("metrics.area." + area)), Count(coverage.Native), Count(coverage.Bridge),
                Count(coverage.Declared), Markup.Escape(Format(Percent(coverage))));
        }
        var total = catalog.Coverage;
        summary.AddRow($"[bold]{Markup.Escape(Strings.T("metrics.total"))}[/]", $"[bold]{Count(total.Native)}[/]", $"[bold]{Count(total.Bridge)}[/]",
            $"[bold]{Count(total.Declared)}[/]", $"[bold]{Markup.Escape(Format(Percent(total)))}[/]");
        AnsiConsole.Write(summary);

        var table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Purple)
            .AddColumn("ID").AddColumn(Strings.T("metrics.name")).AddColumn(Strings.T("metrics.state"))
            .AddColumn(Strings.T("metrics.source"));
        foreach (var metric in catalog.Entries)
        {
            var state = metric.State switch
            {
                MetricState.Native => "[green]native[/]",
                MetricState.Bridge => "[yellow]bridge[/]",
                _ => "[grey]declared[/]"
            };
            var detail = metric.State == MetricState.Declared && metric.DeclaredReason is { } reason
                ? Strings.T(reason)
                : $"{metric.Collector} · {metric.DisplaySource}";
            table.AddRow(metric.Id, Markup.Escape(Strings.T(metric.Name)), state, Markup.Escape(detail));
        }
        AnsiConsole.Write(table);
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("metrics.legend"))}[/]");
        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("metrics.sensorsHint"))}[/]");
    }

    /// <summary>Share of metrics the app reads itself or through a bridge.</summary>
    internal static double Percent(MetricCoverage coverage) =>
        coverage.Total == 0 ? 0 : Math.Round(100d * (coverage.Native + coverage.Bridge) / coverage.Total, 1, MidpointRounding.AwayFromZero);

    private static string Count(int value) => value.ToString(CultureInfo.InvariantCulture);

    private static string Format(double percent) => percent.ToString("0.#", CultureInfo.GetCultureInfo(Strings.Language)) + "%";
}
