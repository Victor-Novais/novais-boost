using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class DiagnosticHtmlTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    private static DiagnosticReport Report(int score, params Finding[] findings) => new(score, findings);

    [Fact]
    public void PageIsSelfContainedAndShowsScoreFindingsAndHardware()
    {
        var finding = new Finding("ram-single-channel", Severity.Warning, "RAM em canal único", "1 pente.", "Instale o segundo pente.");
        var html = DiagnosticHtml.Html(Report(72, finding), ["CPU: Ryzen 5 7600X"], "1.2.3", Now);
        Assert.StartsWith("<!doctype html>", html);
        Assert.Contains("72/100", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Accessibility.Mark(Severity.Warning)), html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("RAM em canal único"), html);
        Assert.Contains("Instale o segundo pente.", html);
        Assert.Contains("Ryzen 5 7600X", html);
        Assert.Contains("v1.2.3", html);
        Assert.DoesNotContain("<script", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("http", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(" src=", html);
    }

    [Theory]
    [InlineData(95, "gain")]
    [InlineData(70, "noise")]
    [InlineData(40, "worse")]
    public void ScoreColorFollowsTheBandAndTheBandWordIsAlwaysThere(int score, string css)
    {
        var html = DiagnosticHtml.Html(Report(score), [], "1.0.0", Now);
        Assert.Contains($"score {css}", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Accessibility.Mark(Accessibility.ScoreBand(score))), html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T("diagnosticHtml.none")), html);
    }

    [Fact]
    public void UserTextIsEscapedAndFileNameIsStable()
    {
        var html = DiagnosticHtml.Html(Report(50, new Finding("x", Severity.Critical, "<script>alert(1)</script>", "d", "r")), ["GPU: <b>x</b>"], "1.0.0", Now);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<b>x</b>", html);
        Assert.Equal("diagnostico-20261204-100000.html", DiagnosticHtml.FileName(Now));
    }
}
