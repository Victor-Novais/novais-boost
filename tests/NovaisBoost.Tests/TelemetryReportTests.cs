using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class TelemetryReportTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 3, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void RowsKeepTheLatestReadingPerDimensionInCatalogOrder()
    {
        var rows = TelemetryReport.Rows(
        [
            new MetricSample("NW-01", At, 30, "ICMP echo", Dimension: "1.1.1.1"),
            new MetricSample("NW-01", At.AddSeconds(5), 25, "ICMP echo", Dimension: "1.1.1.1"),
            new MetricSample("NW-01", At, 2, "ICMP echo", Dimension: "gateway"),
            new MetricSample("FR-01", At, 144, "PresentMon CSV"),
            new MetricSample("ZZ-99", At, 1, "unknown")
        ]);
        Assert.Equal(["FR-01", "NW-01", "NW-01"], rows.Select(row => row.Id));
        Assert.Equal(25, rows[1].Value);
        Assert.Equal("gateway", rows[2].Dimension);
        Assert.Contains(rows[0].Name, new[] { "FPS médio", "Average FPS" });
        Assert.Equal("fps", rows[0].Unit);
        Assert.Equal("frames", rows[0].Area);
    }

    [Fact]
    public void BenchmarkHtmlV2ShowsDistributionPacingAndLatencyBreakdown()
    {
        using var reader = new StreamReader(Path.Combine(AppContext.BaseDirectory, "Fixtures", "presentmon-2.6.csv"));
        var insights = FrameInsightAnalysis.Compute(FrameAnalysis.ReadPresentMonFrames(reader));
        var input = BenchmarkTests.ReportInput();
        var plain = BenchmarkReport.Html(input);
        var html = BenchmarkReport.Html(input with { InsightsBefore = insights, InsightsAfter = insights with { DroppedPercent = 1 } });
        Assert.DoesNotContain(System.Net.WebUtility.HtmlEncode(Strings.T("report.distribution")), plain);
        foreach (var key in new[] { "report.distribution", "report.pacing", "report.latency", "report.latencyQueue", "report.pcLatency" })
            Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T(key)), html);
        Assert.Contains("<td>2,0</td><td>1,0</td>", html);
        Assert.Contains("<b>11,0 ms</b>", html);
        Assert.Contains("width:27.27%", html);
        Assert.DoesNotMatch(@"width:\d+,\d", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("NaN", html);

        var zero = insights with { Latency = insights.Latency! with { GameMs = 0, QueueMs = 0, RenderMs = 0, DisplayMs = 0, TotalMs = 0 } };
        Assert.DoesNotContain("NaN", BenchmarkReport.Html(input with { InsightsAfter = zero }));
        Assert.DoesNotContain("∞", BenchmarkReport.Html(input with { InsightsAfter = zero }));
    }

    [Fact]
    public void BenchmarkHtmlShowsTelemetryWithSourcesOnlyWhenPresent()
    {
        var input = BenchmarkTests.ReportInput();
        Assert.DoesNotContain("FR-01", BenchmarkReport.Html(input));

        var before = TelemetryReport.Rows([new MetricSample("FR-01", At, 140, "PresentMon CSV"), new MetricSample("SY-20", At, null, "Center", Text: "<b>AV</b>")]);
        var after = TelemetryReport.Rows([new MetricSample("FR-01", At, 150.4, "PresentMon CSV"), new MetricSample("EN-01", At, 2.5, "PresentMon + battery discharge"), new MetricSample("LT-01", At, null, "PresentMon MsPCLatency",
            MetricQuality.Unavailable)]);
        var html = BenchmarkReport.Html(input with { TelemetryBefore = before, TelemetryAfter = after });
        Assert.Contains($"<td>FR-01 {System.Net.WebUtility.HtmlEncode(before[0].Name)}</td><td>140 fps</td><td>150 fps</td><td>PresentMon CSV</td>", html);
        Assert.Contains("&lt;b&gt;AV&lt;/b&gt;", html);
        Assert.Contains("EN-01 " + Strings.T(MetricCatalog.LoadEmbedded().Find("EN-01")!.Name), html);
        Assert.Contains("2,5 FPS/W", html);
        Assert.DoesNotContain("<b>AV</b>", html);
        Assert.Contains("<td>—</td><td>—</td><td>PresentMon MsPCLatency</td>", html);
    }
}
