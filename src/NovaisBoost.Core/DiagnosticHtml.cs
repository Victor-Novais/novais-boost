using System.Globalization;
using System.Net;
using System.Text;

namespace NovaisBoost.Core;

/// <summary>F39.6: a self-contained page (inline CSS, no scripts, no internet) with the health score and the findings, to share or print.</summary>
public static class DiagnosticHtml
{
    private const string Styles = """
        :root { --bg: #0f0a1a; --card: #1a1229; --text: #f5f3ff; --muted: #a39cb8; --purple: #a855f7;
                --gain: #22c55e; --worse: #ef4444; --noise: #eab308; --line: #2e2345; }
        * { box-sizing: border-box; }
        body { margin: 0; background: var(--bg); color: var(--text); font: 15px/1.5 "Segoe UI", system-ui, sans-serif; }
        main { max-width: 920px; margin: 0 auto; padding: 24px 16px 48px; }
        .brand { font-size: 34px; font-weight: 900; letter-spacing: 2px; }
        .brand .n { background: linear-gradient(90deg, #7c3aed, #a855f7, #c084fc); -webkit-background-clip: text; background-clip: text; color: transparent; }
        .muted { color: var(--muted); }
        .card { background: var(--card); border: 1px solid var(--line); border-radius: 12px; padding: 16px 20px; margin-top: 16px; }
        .score { font-size: 44px; font-weight: 900; }
        .gain { color: var(--gain); } .worse { color: var(--worse); } .noise { color: var(--noise); }
        .tag { font-weight: 800; }
        ul { margin: 6px 0 0; padding-left: 20px; }
        """;

    public static string FileName(DateTimeOffset createdAt) => $"diagnostico-{createdAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}.html";

    internal static string FormatLocalizedDate(DateTimeOffset value, CultureInfo culture) =>
        value.ToString("g", culture).Replace('\u00A0', ' ').Replace('\u202F', ' ');

    internal static string Document(string title, string appVersion, DateTimeOffset createdAt, string content, string? language = null)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        var actualLanguage = language ?? Strings.Language;
        var culture = CultureInfo.GetCultureInfo(actualLanguage);
        return $$"""
            <!doctype html>
            <html lang="{{E(actualLanguage)}}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>NOVAIS boost · {{E(title)}}</title>
            <style>
            {{Styles}}
            </style>
            </head>
            <body>
            <main>
            <div class="brand"><span class="n">NOVAIS</span> boost</div>
            <div class="muted">{{E(title)}} · {{E(FormatLocalizedDate(createdAt, culture))}} · v{{E(appVersion)}}</div>
            {{content}}
            </main>
            </body>
            </html>
            """;
    }

    public static string Html(DiagnosticReport report, IReadOnlyList<string> hardware, string appVersion,
        DateTimeOffset createdAt, ProblemsFoundReport? problemsFound = null)
    {
        static string E(string text) => WebUtility.HtmlEncode(text);
        var problems = problemsFound ?? ProblemsFound.Build(report);
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        var band = Accessibility.ScoreBand(report.Score);
        var css = band switch { null => "gain", Severity.Warning => "noise", _ => "worse" };
        var html = new StringBuilder();
        html.Append(culture, $$"""
            <!doctype html>
            <html lang="{{E(Strings.Language)}}">
            <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width, initial-scale=1">
            <title>NOVAIS boost · {{E(Strings.T("diagnosticHtml.title"))}}</title>
            <style>
            {{Styles}}
            </style>
            </head>
            <body>
            <main>
            <div class="brand"><span class="n">NOVAIS</span> boost</div>
            <div class="muted">{{E(Strings.T("diagnosticHtml.title"))}} · {{E(FormatLocalizedDate(createdAt, culture))}} · v{{E(appVersion)}}</div>
            <section class="card">
            <div class="muted">{{E(Strings.T("diagnosticHtml.score"))}}</div>
            <div class="score {{css}}">{{report.Score}}/100</div>
            <div class="tag {{css}}">{{E(Accessibility.Mark(band))}}</div>
            </section>

            """);
        html.Append("<section class=\"card\">\n<div><b>").Append(E(problems.Title)).Append(" · ")
            .Append(E(Strings.T("diagnosticHtml.findings", problems.Items.Count))).Append("</b></div>\n");
        if (problems.Items.Count == 0)
            html.Append("<p>").Append(E(problems.EmptyText)).Append("</p>\n");
        foreach (var item in problems.Items)
        {
            var tone = item.Severity switch { Severity.Critical => "worse", Severity.Warning => "noise", _ => "muted" };
            html.Append("<p><span class=\"tag ").Append(tone).Append("\">").Append(E(Accessibility.Mark(item.Severity))).Append("</span> <b>")
                .Append(E(item.Title)).Append("</b><br><span class=\"muted\">").Append(E(item.Detail)).Append("</span><br>→ ")
                .Append(E(item.Action)).Append("</p>\n<p class=\"muted\">").Append(E(item.EstimatedImpactText)).Append("<br>")
                .Append(E(item.GainText)).Append("</p>\n");
        }
        if (problems.CommunityEstimates.Count > 0)
        {
            html.Append("<h2>").Append(E(problems.CommunityTitle)).Append("</h2>\n");
            foreach (var estimate in problems.CommunityEstimates)
                html.Append("<p>").Append(E(ProblemsFound.CollectiveLabel(estimate))).Append("</p>\n");
        }
        html.Append("</section>\n<section class=\"card\">\n<div><b>Hardware</b></div>\n<ul>\n");
        foreach (var line in hardware)
            html.Append("<li>").Append(E(line)).Append("</li>\n");
        html.Append("</ul>\n</section>\n<section class=\"card muted\">").Append(E(Strings.T("diagnosticHtml.privacy"))).Append("</section>\n</main>\n</body>\n</html>\n");
        return html.ToString();
    }
}
