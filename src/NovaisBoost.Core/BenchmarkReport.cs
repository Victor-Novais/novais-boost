using System.Globalization;
using System.Net;
using System.Text;

namespace NovaisBoost.Core;

/// <summary>
/// The PresentMon console build bundled in the package (tools\). scripts/build.ps1 downloads exactly this file and checks
/// this hash; the app checks it again before running it. A test keeps both in sync.
/// </summary>
public static class PresentMonTool
{
    public const string Version = "2.6.0";
    public const string FileName = "PresentMon-" + Version + "-x64.exe";
    public const string Sha256 = "b2a706bc6ad475749e3b7e3409263aa1e6906d45bdcf993f6dbc0f660188f1af";
    public const string Url = "https://github.com/GameTechDev/PresentMon/releases/download/v" + Version + "/" + FileName;

    /// <summary>
    /// Command line of one capture. PresentMon 2.6 writes MsPCLatency only with --track_pc_latency and FrameType only with
    /// --track_frame_type (PresentMon/CsvOutput.cpp and CommandLine.cpp, tag v2.6.0). Both are harmless without game markers.
    /// </summary>
    public static IReadOnlyList<string> Arguments(string processName, string csvPath, int seconds) =>
    [
        "--process_name", processName, "--output_file", csvPath, "--timed", seconds.ToString(CultureInfo.InvariantCulture),
        "--terminate_after_timed", "--stop_existing_session", "--no_console_stats", "--track_pc_latency", "--track_frame_type"
    ];

    /// <summary>Starts an isolated monitor session without stopping any other PresentMon session.</summary>
    public static IReadOnlyList<string> MonitorArguments(string processName, string csvPath, string sessionName) =>
    [
        "--process_name", processName, "--output_file", csvPath, "--session_name", sessionName,
        "--terminate_on_proc_exit", "--no_console_stats", "--no_track_gpu", "--no_track_input", "--no_track_display"
    ];
}

/// <param name="Hardware">Short lines such as "CPU: AMD Ryzen 5 7600X".</param>
/// <param name="Tweaks">Names of the tweaks applied between "before" and "after".</param>
public sealed record BenchmarkReportInput(string AppVersion, DateTimeOffset CreatedAt, string Game, string Group,
    IReadOnlyList<string> Hardware, IReadOnlyList<string> Tweaks, SessionResult Result,
    IReadOnlyList<FrameStats> Before, IReadOnlyList<FrameStats> After, double[]? TimelineBefore, double[]? TimelineAfter,
    IReadOnlyList<Telemetry.TelemetryRow>? TelemetryBefore = null, IReadOnlyList<Telemetry.TelemetryRow>? TelemetryAfter = null,
    FrameInsights? InsightsBefore = null, FrameInsights? InsightsAfter = null);

/// <summary>Self-contained HTML report (inline CSS and SVG, no scripts, no internet) to share a before × after test.</summary>
public static class BenchmarkReport
{
    private static readonly CultureInfo PtBr = CultureInfo.GetCultureInfo("pt-BR");

    public static string FileName(DateTimeOffset createdAt) =>
        $"benchmark-{createdAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.html";

    public static string Html(BenchmarkReportInput input)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        string N(double value, string format) => value.ToString(format, PtBr);
        var verdict = input.Result.Overall;
        var verdictClass = verdict switch { Verdict.RealGain => "gain", Verdict.Worse => "worse", _ => "noise" };

        var html = new StringBuilder();
        html.Append(global::NovaisBoost.Core.Strings.T("legacy.a23e6dc005d7770c", E(input.Game), E(input.CreatedAt.ToString("dd/MM/yyyy HH:mm", PtBr)), E(input.AppVersion), E(input.Game), E(input.Group), verdictClass, E(BenchmarkSession.Describe(verdict)), input.Before.Count, input.After.Count, N(BenchmarkSession.WarmupSeconds, "0"), N(BenchmarkSession.Resamples, "N0"), SummaryCard(input) + GainIndexCard(input)));
        foreach (var metric in input.Result.Metrics)
        {
            var format = metric.Metric == BenchmarkMetric.P99FrameTimeMs ? "0.0" : "0";
            var canPresent = GainIndexAnalysis.CanPresentNumericGain(metric, input.Result.GainIndex);
            var css = !canPresent ? "noise" : metric.Verdict switch { Verdict.RealGain => "gain", Verdict.Worse => "worse", _ => "noise" };
            var change = canPresent ? N(metric.ChangePercent, "+0.0;-0.0;0.0") + "%"
                : input.Result.GainIndex?.IsUnstable == true ? E(Strings.T("gain.unstableShort")) : E(Strings.T("problems.noProvenGain"));
            var interval = canPresent
                ? N(metric.CiLowPercent, "+0.0;-0.0;0.0") + "% a " + N(metric.CiHighPercent, "+0.0;-0.0;0.0") + "%"
                : "—";
            var verdictText = input.Result.GainIndex is { IsUnstable: true } unstable ? GainIndexAnalysis.Describe(unstable)
                : input.Result.GainIndex is { Verdict: Verdict.WithinNoise } noProven ? GainIndexAnalysis.Describe(noProven)
                : BenchmarkSession.Describe(metric.Verdict);
            html.Append(PtBr, $"<tr><td>{E(BenchmarkSession.Name(metric.Metric))}</td>" +
                $"<td>{N(metric.Before.Mean, format)} ± {N(metric.Before.StdDev, format)}</td>" +
                $"<td>{N(metric.After.Mean, format)} ± {N(metric.After.StdDev, format)}</td>" +
                $"<td>{change}</td>" +
                $"<td>{interval}</td>" +
                $"<td class=\"{css}\">{E(verdictText)}</td></tr>\n");
        }
        html.Append("</table>\n</section>\n");

        foreach (var (rounds, side) in new[] { (input.Before, "benchmark.stuttersBefore"), (input.After, "benchmark.stuttersAfter") })
        {
            var counts = rounds.Select(round => round.StutterBreakdown).OfType<StutterCounts>().ToArray();
            if (counts.Length > 0 && counts.Length == rounds.Count)
                html.Append("<p>").Append(E(Strings.T(side))).Append(' ')
                    .Append(E(Strings.T("benchmark.stutters", counts.Sum(c => c.Mild), counts.Sum(c => c.Moderate), counts.Sum(c => c.Severe))))
                    .Append("</p>\n");
        }

        if (Chart(input.TimelineBefore, input.TimelineAfter) is { } chart)
            html.Append(global::NovaisBoost.Core.Strings.T("legacy.641ad0356758f4b2") +
                global::NovaisBoost.Core.Strings.T("legacy.defc3099e25c2c22"))
                .Append(chart).Append("</section>\n");

        AppendInsights(html, input.InsightsBefore, input.InsightsAfter);
        AppendTelemetry(html, input.TelemetryBefore ?? [], input.TelemetryAfter ?? []);

        var bottleneck = input.After.Concat(input.Before).Select(stats => stats.Bottleneck).FirstOrDefault(item => item != Bottleneck.Unknown);
        html.Append("<section class=\"card\">\n<div><b>Hardware</b></div>\n<ul>\n");
        foreach (var line in input.Hardware)
            html.Append(PtBr, $"<li>{E(line)}</li>\n");
        if (bottleneck != Bottleneck.Unknown)
            html.Append(global::NovaisBoost.Core.Strings.T("legacy.390e89220c3954b1", E(Describe(bottleneck))));
        html.Append(global::NovaisBoost.Core.Strings.T("legacy.b8e7f30a5a36d288"));
        foreach (var tweak in input.Tweaks)
            html.Append(PtBr, $"<li>{E(tweak)}</li>\n");
        if (input.Tweaks.Count == 0)
            html.Append(global::NovaisBoost.Core.Strings.T("legacy.f99a489f9628379e"));
        html.Append("</ul>\n</section>\n").Append(ShareCard()).Append("</main>\n</body>\n</html>\n");
        return html.ToString();
    }

    /// <summary>Public page where measured results are published (F39.6).</summary>
    public const string ResultsUrl = "https://github.com/Victor-Novais/novais-boost/blob/main/docs/RESULTADOS.md";

    /// <summary>F39.6: the two numbers people ask about first, each with an arrow and a word so color is never the only signal.</summary>
    internal static string SummaryCard(BenchmarkReportInput input)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        var html = new StringBuilder("<section class=\"card summary\">\n<div class=\"tiles\">\n");
        foreach (var metric in new[] { BenchmarkMetric.AverageFps, BenchmarkMetric.OnePercentLowFps })
        {
            if (input.Result.Metrics.FirstOrDefault(item => item.Metric == metric) is not { } result)
                continue;
            var canPresent = GainIndexAnalysis.CanPresentNumericGain(result, input.Result.GainIndex);
            var (css, glyph) = !canPresent ? ("noise", "≈") : result.Verdict switch { Verdict.RealGain => ("gain", "▲"), Verdict.Worse => ("worse", "▼"), _ => ("noise", "≈") };
            var change = canPresent ? result.ChangePercent.ToString("+0.0;-0.0;0.0", PtBr) + "%"
                : input.Result.GainIndex?.IsUnstable == true ? E(Strings.T("gain.unstableShort")) : E(Strings.T("problems.noProvenGain"));
            var description = canPresent ? BenchmarkSession.Describe(result.Verdict)
                : input.Result.GainIndex?.IsUnstable == true ? Strings.T("gain.unstableShort") : Strings.T("problems.noProvenGain");
            html.Append(PtBr, $"<div class=\"tile\"><div class=\"muted\">{E(BenchmarkSession.Name(metric))}</div>" +
                $"<div class=\"big {css}\">{glyph} {change}</div>" +
                $"<div class=\"{css}\">{E(description)}</div>" +
                $"<div class=\"muted\">{result.Before.Mean.ToString("0", PtBr)} → {result.After.Mean.ToString("0", PtBr)}</div></div>\n");
        }
        return html.Append("</div>\n</section>\n").ToString();
    }

    internal static string GainIndexCard(BenchmarkReportInput input)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        var html = new StringBuilder("<section class=\"card gain-index\">\n<div><b>");
        html.Append(E(Strings.T("gain.summaryTitle"))).Append("</b></div>\n");
        if (input.Result.GainIndex is not { } result)
            html.Append("<p>").Append(E(Strings.T("gain.unavailable"))).Append("</p>\n");
        else
            html.Append("<p><b>GN-01:</b> ").Append(E(GainIndexAnalysis.Describe(result))).Append("</p>\n")
                .Append("<p><b>GN-02:</b> ").Append(E(GainIndexAnalysis.DescribeStability(result))).Append("</p>\n");
        return html.Append("</section>\n").ToString();
    }

    /// <summary>F39.6: how to share the file safely and where to compare with public results.</summary>
    internal static string ShareCard() =>
        "<section class=\"card share\">\n<div><b>" + WebUtility.HtmlEncode(Strings.T("report.shareTitle")) + "</b></div>\n<p>" +
        WebUtility.HtmlEncode(Strings.T("report.shareText")) + "</p>\n<p><a href=\"" + ResultsUrl + "\">" +
        WebUtility.HtmlEncode(Strings.T("report.shareLink")) + "</a></p>\n</section>\n";

    /// <summary>F35.11: distribution, pacing, dropped frames, render queue and the latency breakdown of each side.</summary>
    private static void AppendInsights(StringBuilder html, FrameInsights? before, FrameInsights? after)
    {
        if (before is null && after is null)
            return;
        static string E(string text) => WebUtility.HtmlEncode(text);
        static string N(double? value, string format) => value is { } number ? number.ToString(format, PtBr) : "—";
        var sides = new[] { (Strings.T("report.before"), before, "#a39cb8"), (Strings.T("report.after"), after, "#a855f7") };

        html.Append("<section class=\"card\">\n<div><b>").Append(E(Strings.T("report.distribution"))).Append("</b> <span class=\"muted\">")
            .Append(E(Strings.T("report.distributionHint"))).Append("</span></div>\n");
        var buckets = (before ?? after)!.Histogram;
        for (var index = 0; index < buckets.Count; index++)
        {
            var bucket = buckets[index];
            var label = bucket.ToMs is { } to ? $"{N(bucket.FromMs, "0.#")}–{N(to, "0.#")} ms" : $"≥ {N(bucket.FromMs, "0.#")} ms";
            html.Append("<div style=\"display:flex;gap:8px;align-items:center;margin-top:4px\"><span class=\"muted\" style=\"width:110px\">")
                .Append(E(label)).Append("</span><div style=\"flex:1\">");
            foreach (var (name, insights, color) in sides)
            {
                if (insights is null || index >= insights.Histogram.Count)
                    continue;
                var percent = insights.Histogram[index].Percent;
                html.Append("<div title=\"").Append(E(name)).Append("\" style=\"height:7px;margin:2px 0;border-radius:3px;background:").Append(color)
                    .Append(";width:").Append(Css(Math.Max(0.5, percent))).Append("%\"></div>");
            }
            html.Append("</div><span style=\"width:120px;text-align:right\">");
            html.Append(E(string.Join(" · ", sides.Where(side => side.Item2 is not null && index < side.Item2.Histogram.Count)
                .Select(side => N(side.Item2!.Histogram[index].Percent, "0.0") + "%"))));
            html.Append("</span></div>\n");
        }
        html.Append("</section>\n");

        html.Append("<section class=\"card table\">\n<div><b>").Append(E(Strings.T("report.pacing"))).Append("</b></div>\n<table>\n<tr><th></th><th>")
            .Append(E(Strings.T("report.before"))).Append("</th><th>").Append(E(Strings.T("report.after"))).Append("</th></tr>\n");
        foreach (var (label, select, format) in new (string, Func<FrameInsights, double?>, string)[]
        {
            (Strings.T("report.stdDev"), insights => insights.FrameTimeStdDevMs, "0.00"),
            (Strings.T("report.cv"), insights => 100 * insights.FrameTimeCv, "0.0"),
            (Strings.T("report.pacingValue"), insights => insights.PacingMs, "0.00"),
            (Strings.T("report.dropped"), insights => insights.DroppedPercent, "0.0"),
            (Strings.T("report.generated"), insights => insights.GeneratedFrames, "0"),
            (Strings.T("report.queue"), insights => insights.RenderQueueFrames, "0.0")
        })
            html.Append("<tr><td>").Append(E(label)).Append("</td><td>").Append(E(N(before is null ? null : select(before), format)))
                .Append("</td><td>").Append(E(N(after is null ? null : select(after), format))).Append("</td></tr>\n");
        html.Append("</table>\n</section>\n");

        if (sides.All(side => side.Item2?.Latency is null))
            return;
        var colors = new[] { "#7c3aed", "#eab308", "#22c55e", "#38bdf8" };
        var names = new[] { Strings.T("report.latencyGame"), Strings.T("report.latencyQueue"), Strings.T("report.latencyRender"), Strings.T("report.latencyDisplay") };
        var longest = sides.Select(side => side.Item2?.Latency?.TotalMs ?? 0).Max();
        if (longest <= 0)
            return;
        html.Append("<section class=\"card\">\n<div><b>").Append(E(Strings.T("report.latency"))).Append("</b> <span class=\"muted\">")
            .Append(E(Strings.T("report.latencyHint"))).Append("</span></div>\n");
        foreach (var (name, insights, _) in sides)
        {
            if (insights?.Latency is not { } latency)
                continue;
            html.Append(PtBr, $"<div style=\"margin-top:10px\">{E(name)}: <b>{N(latency.TotalMs, "0.0")} ms</b>");
            if (latency.PcLatencyMs is { } pc)
                html.Append(PtBr, $" <span class=\"muted\">· {E(Strings.T("report.pcLatency"))} {N(pc, "0.0")} ms</span>");
            html.Append("</div>\n<div style=\"display:flex;height:16px;border-radius:4px;overflow:hidden;background:var(--line)\">");
            var parts = new[] { latency.GameMs, latency.QueueMs, latency.RenderMs, latency.DisplayMs };
            for (var index = 0; index < parts.Length; index++)
                html.Append("<div title=\"").Append(E($"{names[index]} {N(parts[index], "0.0")} ms")).Append("\" style=\"background:")
                    .Append(colors[index]).Append(";width:").Append(Css(100 * parts[index] / longest)).Append("%\"></div>");
            html.Append("</div>\n");
        }
        html.Append("<div class=\"muted\" style=\"margin-top:8px\">");
        for (var index = 0; index < names.Length; index++)
            html.Append(PtBr, $"<span class=\"legend\"><span style=\"background:{colors[index]}\"></span>{E(names[index])}</span>");
        html.Append("</div>\n</section>\n");
    }

    /// <summary>CSS numbers always use a dot, whatever the report language.</summary>
    private static string Css(double value) => value.ToString("0.##", CultureInfo.InvariantCulture);

    private static void AppendTelemetry(StringBuilder html, IReadOnlyList<Telemetry.TelemetryRow> before, IReadOnlyList<Telemetry.TelemetryRow> after)
    {
        if (before.Count == 0 && after.Count == 0)
            return;
        static string E(string text) => WebUtility.HtmlEncode(text);
        static string Value(Telemetry.TelemetryRow? row) => row switch
        {
            null => "—",
            { Text: { } text } => text,
            { Value: double value } => value.ToString(Math.Abs(value) >= 100 ? "N0" : "0.##", PtBr) + " " + row.Unit,
            _ => "—"
        };
        var keys = before.Concat(after).Select(row => (row.Id, row.Dimension)).Distinct().ToArray();
        html.Append("<section class=\"card table\">\n<div><b>").Append(E(Strings.T("report.telemetry"))).Append("</b> <span class=\"muted\">")
            .Append(E(Strings.T("report.telemetryHint"))).Append("</span></div>\n<table>\n<tr><th>")
            .Append(E(Strings.T("metrics.name"))).Append("</th><th>").Append(E(Strings.T("report.before"))).Append("</th><th>")
            .Append(E(Strings.T("report.after"))).Append("</th><th>").Append(E(Strings.T("metrics.source"))).Append("</th></tr>\n");
        foreach (var (id, dimension) in keys)
        {
            var old = before.FirstOrDefault(row => row.Id == id && row.Dimension == dimension);
            var current = after.FirstOrDefault(row => row.Id == id && row.Dimension == dimension);
            var row = current ?? old!;
            var name = row.Name + (dimension is null ? "" : $" · {dimension}");
            html.Append("<tr><td>").Append(E($"{id} {name}")).Append("</td><td>").Append(E(Value(old))).Append("</td><td>")
                .Append(E(Value(current))).Append("</td><td>").Append(E(row.Source)).Append("</td></tr>\n");
        }
        html.Append("</table>\n</section>\n");
    }

    public static string Describe(Bottleneck bottleneck) => bottleneck switch
    {
        Bottleneck.Gpu => global::NovaisBoost.Core.Strings.T("legacy.066e08a463e44792"),
        Bottleneck.CpuOrSystem => global::NovaisBoost.Core.Strings.T("legacy.6afd8efbfc13ea44"),
        Bottleneck.FrameLimit => global::NovaisBoost.Core.Strings.T("legacy.8fca63604ef0f4c7"),
        _ => global::NovaisBoost.Core.Strings.T("legacy.f7908086ae436e5e")
    };

    /// <summary>Inline SVG with the before and after frame time lines on the same scale.</summary>
    public static string? Chart(double[]? before, double[]? after)
    {
        var series = new[] { (Values: before, Color: "#a39cb8"), (Values: after, Color: "#a855f7") }
            .Where(item => item.Values is { Length: > 1 }).ToArray();
        if (series.Length == 0)
            return null;
        const double width = 800, height = 220, pad = 24;
        var all = series.SelectMany(item => item.Values!).Where(double.IsFinite).Order().ToArray();
        // Scale to the 99th percentile so one huge hitch does not flatten the rest of the line.
        if (all.Length == 0)
            return null;
        var top = Math.Max(1, FrameAnalysis.Percentile(all, 0.99) * 1.2);

        var svg = new StringBuilder(global::NovaisBoost.Core.Strings.T("legacy.dcdb46ca6381759a", width, height));
        for (var step = 0; step <= 4; step++)
        {
            var y = pad + (height - 2 * pad) * step / 4;
            var label = (top * (4 - step) / 4).ToString("0.#", PtBr);
            svg.Append(string.Create(CultureInfo.InvariantCulture,
                $"<line x1=\"40\" x2=\"{width}\" y1=\"{y:0.#}\" y2=\"{y:0.#}\" stroke=\"#2e2345\"/><text x=\"0\" y=\"{y + 4:0.#}\" fill=\"#a39cb8\" font-size=\"12\">"))
                .Append(label).Append("</text>\n");
        }
        foreach (var (values, color) in series)
        {
            var points = values!.Select((value, index) =>
            {
                var x = 40 + (width - 40) * index / (values!.Length - 1);
                var y = pad + (height - 2 * pad) * (1 - Math.Min(value, top) / top);
                return string.Create(CultureInfo.InvariantCulture, $"{x:0.#},{y:0.#}");
            });
            svg.Append(CultureInfo.InvariantCulture, $"<polyline fill=\"none\" stroke=\"{color}\" stroke-width=\"1.5\" points=\"{string.Join(' ', points)}\"/>\n");
        }
        return svg.Append("</svg>\n").ToString();
    }
}
