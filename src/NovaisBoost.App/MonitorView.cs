using System.Globalization;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace NovaisBoost.App;

internal sealed record MonitorOptions(TimeSpan? Duration, string? CsvPath, string? ErrorKey)
{
    internal static MonitorOptions Parse(string[] args)
    {
        TimeSpan? duration = null;
        string? csv = null;
        for (var index = 0; index < args.Length; index++)
        {
            if (args[index].Equals("--segundos", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || !int.TryParse(args[++index], NumberStyles.None, CultureInfo.InvariantCulture, out var seconds) ||
                    seconds is < 1 or > 86_400)
                    return new(null, null, "monitor.badDuration");
                duration = TimeSpan.FromSeconds(seconds);
            }
            else if (args[index].Equals("--csv", StringComparison.OrdinalIgnoreCase))
            {
                if (index + 1 >= args.Length || args[index + 1].StartsWith("--", StringComparison.Ordinal))
                    return new(null, null, "monitor.badCsv");
                csv = args[++index];
            }
        }
        return new(duration, csv, null);
    }
}

/// <summary>F34.7: live panel of the native sources ("--monitor"), with an optional CSV log of every reading.</summary>
internal static class MonitorView
{
    internal static readonly TimeSpan Interval = TimeSpan.FromSeconds(1);

    internal static IReadOnlyList<ITelemetrySource> DefaultSources() =>
        [new PerfCounterSource(), new MemorySource(), new CpuCoresSource(), new DiskCountersSource(), new GpuEngineSource(),
            new NvmlSource(), new DxgiSource(), new GameThreadSource(), new EnergyMeterSource(), new AdlxSource(), new IgclSource(),
            new SensorBridgeSource()];

    internal static int Run(MonitorOptions options, IActionLog log) =>
        Run(options, MetricCatalog.LoadEmbedded(), DefaultSources(), log, TimeProvider.System, KeyPressed, Thread.Sleep,
            AnsiConsole.Profile.Capabilities.Interactive && !Console.IsOutputRedirected);

    internal static int Run(MonitorOptions options, MetricCatalog catalog, IEnumerable<ITelemetrySource> sources, IActionLog log,
        TimeProvider clock, Func<bool> stopRequested, Action<TimeSpan> wait, bool live)
    {
        using var host = new TelemetryHost(catalog, sources, TelemetryHost.MonitorBudget, log, clock, capacity: 600);
        using var csv = options.CsvPath is null ? null : OpenCsv(options.CsvPath);
        var written = new Dictionary<(string, string?), DateTimeOffset>();
        var started = clock.GetTimestamp();
        var ticks = 0;
        host.Start();
        if (host.States.Values.All(state => state != TelemetrySourceState.Active))
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("monitor.noSources"))}[/]");
            return 1;
        }

        bool Running() => !stopRequested() && (options.Duration is not { } limit || clock.GetElapsedTime(started) < limit);

        void Tick()
        {
            host.Sample();
            ticks++;
            if (csv is not null)
                AppendCsv(csv, host.Session.Report(includeStatistics: false), written);
        }

        AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("monitor.hint"))}[/]");
        if (live)
        {
            AnsiConsole.Live(Render(catalog, host)).Start(context =>
            {
                while (Running())
                {
                    Tick();
                    context.UpdateTarget(Render(catalog, host));
                    wait(Interval);
                }
            });
        }
        else
        {
            while (Running())
            {
                Tick();
                wait(Interval);
            }
            AnsiConsole.Write(Render(catalog, host));
        }

        log.Info($"Monitor: {ticks} leitura(s), fontes {string.Join(", ", host.States.Select(item => $"{item.Key}={item.Value}"))}.");
        if (options.CsvPath is not null)
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("monitor.csvSaved", options.CsvPath)));
        return 0;
    }

    /// <summary>Console.KeyAvailable throws when input is redirected; then only --segundos or Ctrl+C ends the monitor.</summary>
    internal static bool KeyPressed() => !Console.IsInputRedirected && Console.KeyAvailable;

    internal static IRenderable Render(MetricCatalog catalog, TelemetryHost host)
    {
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Purple)
            .AddColumn(Strings.T("metrics.area")).AddColumn(Strings.T("metrics.name"))
            .AddColumn(new TableColumn(Strings.T("monitor.now")).RightAligned()).AddColumn(new TableColumn(Strings.T("monitor.mean")).RightAligned())
            .AddColumn(new TableColumn(Strings.T("monitor.min")).RightAligned()).AddColumn(new TableColumn(Strings.T("monitor.max")).RightAligned());
        var rows = host.Session.Report()
            .Select(report => (Report: report, Metric: catalog.Find(report.MetricId)!))
            .OrderBy(row => Array.IndexOf(MetricsView.Areas, row.Metric.Area)).ThenBy(row => row.Report.MetricId, StringComparer.Ordinal);
        foreach (var (report, metric) in rows)
        {
            var name = Strings.T(metric.Name) + (report.Dimension is { } dimension ? $" · {dimension}" : "");
            var statistics = report.Statistics;
            table.AddRow(Markup.Escape(Strings.T("metrics.area." + metric.Area)), Markup.Escape(name),
                Markup.Escape(Format(report.Latest?.Value, metric.Unit)), Markup.Escape(Format(statistics?.Mean, metric.Unit)),
                Markup.Escape(Format(statistics?.Minimum, metric.Unit)), Markup.Escape(Format(statistics?.Maximum, metric.Unit)));
        }
        var states = string.Join(" · ", host.States.Select(item => $"{item.Key}: {item.Value}"));
        return new Rows(table, new Markup($"[grey]{Markup.Escape(states)}[/]"));
    }

    internal static string Format(double? value, string unit)
    {
        if (value is not double number)
            return "—";
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        return unit switch
        {
            "bytes" => (number / (1L << 30)).ToString("0.00", culture) + " GiB",
            "bytes/s" => (number / (1 << 20)).ToString("0.0", culture) + " MiB/s",
            "bits/s" => (number / 1_000_000).ToString("N0", culture) + " Mbit/s",
            "state" => Strings.T(number > 0 ? "monitor.yes" : "monitor.no"),
            "%" => number.ToString("0.0", culture) + "%",
            "events/s" => number.ToString("N0", culture) + "/s",
            _ => number.ToString(Math.Abs(number) >= 100 ? "0" : "0.##", culture) + " " + unit
        };
    }

    private static StreamWriter OpenCsv(string path)
    {
        var full = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(full)!);
        var writer = new StreamWriter(full, append: false, new System.Text.UTF8Encoding(false)) { AutoFlush = true };
        writer.WriteLine(TelemetrySession.CsvHeader);
        return writer;
    }

    private static void AppendCsv(TextWriter output, IReadOnlyList<MetricSeriesReport> reports, Dictionary<(string, string?), DateTimeOffset> written)
    {
        foreach (var report in reports)
        {
            if (report.Latest is not { } sample || written.TryGetValue((report.MetricId, report.Dimension), out var last) && sample.Timestamp <= last)
                continue;
            written[(report.MetricId, report.Dimension)] = sample.Timestamp;
            output.WriteLine(TelemetrySession.CsvRow(sample));
        }
    }
}
