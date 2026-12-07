using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class DiagnosticHtmlTests : IDisposable
{
    private readonly string _previousLanguage = Strings.Language;
    private static readonly DateTimeOffset Now = new(2026, 12, 4, 10, 0, 0, TimeSpan.Zero);

    public DiagnosticHtmlTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_previousLanguage);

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
        Assert.Contains($"<p>{System.Net.WebUtility.HtmlEncode(Strings.T("diagnosticHtml.none"))}</p>\n", html);
    }

    [Fact]
    public void UserTextIsEscapedAndFileNameIsStable()
    {
        var html = DiagnosticHtml.Html(Report(50, new Finding("x", Severity.Critical, "<script>alert(1)</script>", "d", "r")), ["GPU: <b>x</b>"], "1.0.0", Now);
        Assert.DoesNotContain("<script>", html);
        Assert.DoesNotContain("<b>x</b>", html);
        Assert.Equal("diagnostico-20261204-100000.html", DiagnosticHtml.FileName(Now));
    }

    [Fact]
    public void PageKeepsItsLanguageBrandStructureFindingsAndPrivacyFooter()
    {
        var finding = new Finding("stream-idle", Severity.Info, "Encoder", "Sem atividade.", "Verifique a captura.");
        var html = DiagnosticHtml.Html(Report(95, finding), ["CPU: Ryzen 5 7600X"], "1.2.3", Now);
        var culture = System.Globalization.CultureInfo.GetCultureInfo(Strings.Language);
        var encodedMark = System.Net.WebUtility.HtmlEncode(Accessibility.Mark(Severity.Info));

        Assert.Contains($"<html lang=\"{Strings.Language}\">", html);
        Assert.Contains("<meta charset=\"utf-8\">", html);
        Assert.Contains("<meta name=\"viewport\" content=\"width=device-width, initial-scale=1\">", html);
        var encodedTitle = System.Net.WebUtility.HtmlEncode(Strings.T("diagnosticHtml.title"));
        Assert.Contains($"<title>NOVAIS boost · {encodedTitle}</title>", html);
        Assert.Contains(":root { --bg: #0f0a1a;", html);
        Assert.Contains("linear-gradient(90deg, #7c3aed, #a855f7, #c084fc)", html);
        Assert.Contains(".score { font-size: 44px;", html);
        Assert.Contains("<div class=\"brand\"><span class=\"n\">NOVAIS</span> boost</div>", html);
        var formattedDate = Now.ToString("g", culture).Replace('\u00A0', ' ').Replace('\u202F', ' ');
        Assert.Contains($"<div class=\"muted\">{encodedTitle} · {formattedDate} · v1.2.3</div>", html);
        Assert.Contains($"<div class=\"muted\">{System.Net.WebUtility.HtmlEncode(Strings.T("diagnosticHtml.score"))}</div>", html);
        Assert.Contains($"<div><b>{Strings.T("problems.title")} · {Strings.T("diagnosticHtml.findings", 1)}</b></div>", html);
        Assert.Contains($"<span class=\"tag muted\">{encodedMark}</span> <b>Encoder</b><br><span class=\"muted\">Sem atividade.</span><br>→ Verifique a captura.</p>\n", html);
        Assert.Contains("<div><b>Hardware</b></div>\n<ul>\n<li>CPU: Ryzen 5 7600X</li>", html);
        Assert.Contains($"<section class=\"card muted\">{Strings.T("diagnosticHtml.privacy")}</section>", html);
        Assert.EndsWith("</html>\n", html);
    }

    [Fact]
    public void FindingToneMatchesItsSeverity()
    {
        foreach (var (severity, tone) in new[]
        {
            (Severity.Critical, "worse"),
            (Severity.Warning, "noise"),
            (Severity.Info, "muted")
        })
        {
            var html = DiagnosticHtml.Html(Report(70, new Finding("tone", severity, "Title", "Detail", "Action")), [], "1.0.0", Now);
            Assert.Contains($"<span class=\"tag {tone}\">", html);
        }
    }

    [Fact]
    public void ProblemsFoundHtmlUsesImpactOrderActionMeasuredStatusAndQualifiedCollectiveEvidence()
    {
        var diagnostic = Report(70,
            new Finding("secondary", Severity.Info, "Informative", "Detail informative.", "Action informative."),
            new Finding("critical", Severity.Critical, "Critical failure", "Critical detail.", "Fix this first."));
        var estimate = new CommunityGainEstimate("AMD CPU + NVIDIA GPU", "game-mode", 35, 4.2, 1.1, 7.3);
        var problems = ProblemsFound.Build(diagnostic, communityEstimates: [estimate]);

        var html = DiagnosticHtml.Html(diagnostic, [], "1.0.0", Now, problems);

        var critical = html.IndexOf("Critical failure", StringComparison.Ordinal);
        var secondary = html.IndexOf("Informative", StringComparison.Ordinal);
        Assert.InRange(critical, 0, secondary - 1);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T("problems.title")), html);
        Assert.Contains("Fix this first.", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T("problems.notMeasured")), html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T("problems.communityTitle")), html);
        Assert.Contains("1% low para game-mode", html);
        Assert.Contains("N=35", html);
        Assert.Contains(System.Net.WebUtility.HtmlEncode("não medida neste PC"), html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void ProblemsFoundHtmlOmitsTheCommunitySectionWhenThereAreNoEstimates()
    {
        var diagnostic = Report(70, new Finding("local", Severity.Warning, "Local finding", "Detail", "Action"));
        var html = DiagnosticHtml.Html(diagnostic, [], "1.0.0", Now, ProblemsFound.Build(diagnostic));

        Assert.Contains(System.Net.WebUtility.HtmlEncode(Strings.T("problems.title")), html);
        Assert.DoesNotContain(System.Net.WebUtility.HtmlEncode(Strings.T("problems.communityTitle")), html);
    }
}
