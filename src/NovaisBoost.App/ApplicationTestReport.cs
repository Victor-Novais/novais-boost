using System.Globalization;
using System.Net;
using System.Text;
using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record ApplicationTestReportArchive(
    int SchemaVersion,
    ApplicationTestReport ApplicationTest,
    RunReport RunReport);

internal sealed record ApplicationTestReportFiles(string Directory, string Json, string Markdown, string Html);

internal sealed record SavedApplicationTestReport(ApplicationTestReportArchive Report, ApplicationTestReportFiles Files);

internal static class ApplicationTestReportPrivacyRedactor
{
    internal static ApplicationTestReport Redact(ApplicationTestReport report, IEnumerable<string>? privateValues = null)
    {
        var values = privateValues ?? PrivateValues();
        return report with
        {
            Results = report.Results.Select(row => row with
            {
                TweakId = RunReportPrivacyRedactor.RedactText(row.TweakId, values),
                Name = RunReportPrivacyRedactor.RedactText(row.Name, values),
                Error = row.Error is null ? null : RunReportPrivacyRedactor.RedactText(row.Error, values)
            }).ToArray()
        };
    }

    internal static string[] PrivateValues() =>
    [
        Environment.UserName,
        Environment.MachineName,
        Environment.UserDomainName,
        Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
    ];
}

internal static class ApplicationTestReportRenderer
{
    internal static string Markdown(ApplicationTestReportArchive archive, string? language = null)
    {
        var actualLanguage = language ?? Strings.Language;
        var builder = new StringBuilder(RunReportRenderer.Markdown(archive.RunReport, actualLanguage));
        builder.AppendLine().Append("## ").Append(EscapeMarkdown(L(actualLanguage, "applicationTest.reportTitle"))).AppendLine();
        AppendTotals(builder, archive.ApplicationTest, actualLanguage, markdown: true);
        builder.AppendLine().Append('|').Append(EscapeMarkdown(L(actualLanguage, "applicationTest.scope"))).Append('|')
            .Append(EscapeMarkdown(L(actualLanguage, "applicationTest.adjustment"))).Append('|')
            .Append(EscapeMarkdown(L(actualLanguage, "applicationTest.result"))).Append('|')
            .Append(EscapeMarkdown(L(actualLanguage, "applicationTest.backup"))).Append('|')
            .Append(EscapeMarkdown(L(actualLanguage, "applicationTest.readVerified"))).Append('|')
            .Append(EscapeMarkdown(L(actualLanguage, "applicationTest.revertedClean"))).AppendLine("|");
        builder.AppendLine("|---|---|---|---|---|---|");
        foreach (var row in archive.ApplicationTest.Results)
        {
            builder.Append('|').Append(EscapeMarkdown(Scope(row.Scope, actualLanguage))).Append('|')
                .Append(EscapeMarkdown(row.Name)).Append('|')
                .Append(EscapeMarkdown(Status(row.ApplyStatus, actualLanguage))).Append('|')
                .Append(YesNo(row.BackupCreated, actualLanguage)).Append('|')
                .Append(YesNo(row.ReadVerified, actualLanguage)).Append('|')
                .Append(YesNo(row.RevertedClean, actualLanguage)).AppendLine("|");
        }
        return builder.ToString();
    }

    internal static string Html(ApplicationTestReportArchive archive, string? language = null)
    {
        var actualLanguage = language ?? Strings.Language;
        var html = RunReportRenderer.Html(archive.RunReport, actualLanguage);
        var section = new StringBuilder("<section class=\"card\"><h2>")
            .Append(H(L(actualLanguage, "applicationTest.reportTitle"))).AppendLine("</h2>");
        AppendTotals(section, archive.ApplicationTest, actualLanguage, markdown: false);
        section.AppendLine("<table style=\"border-collapse:collapse;width:100%\"><thead><tr>");
        foreach (var key in new[] { "scope", "adjustment", "result", "backup", "readVerified", "revertedClean" })
            section.Append("<th style=\"border-bottom:1px solid #a855f7;padding:8px;text-align:left\">")
                .Append(H(L(actualLanguage, $"applicationTest.{key}"))).AppendLine("</th>");
        section.AppendLine("</tr></thead><tbody>");
        foreach (var row in archive.ApplicationTest.Results)
        {
            section.AppendLine("<tr>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(Scope(row.Scope, actualLanguage))).AppendLine("</td>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(row.Name)).AppendLine("</td>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(Status(row.ApplyStatus, actualLanguage))).AppendLine("</td>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(YesNoText(row.BackupCreated, actualLanguage))).AppendLine("</td>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(YesNoText(row.ReadVerified, actualLanguage))).AppendLine("</td>")
                .Append("<td style=\"border-bottom:1px solid #2e2345;padding:8px\">").Append(H(YesNoText(row.RevertedClean, actualLanguage))).AppendLine("</td>")
                .AppendLine("</tr>");
        }
        section.AppendLine("</tbody></table></section>");
        var closingBody = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);
        return closingBody >= 0 ? html.Insert(closingBody, section.ToString()) : html + section;
    }

    private static void AppendTotals(StringBuilder builder, ApplicationTestReport report, string language, bool markdown)
    {
        var lines = new[]
        {
            ("applicationTest.totalAdjustments", report.CatalogAdjustments),
            ("applicationTest.knownIndividual", report.IndividualResultsKnown),
            ("applicationTest.individualRevertedClean", report.IndividuallyRevertedClean)
        };
        foreach (var (key, value) in lines)
        {
            if (markdown)
                builder.Append("- **").Append(EscapeMarkdown(L(language, key))).Append("**: ").AppendLine(value.ToString(CultureInfo.InvariantCulture));
            else
                builder.Append("<p><strong>").Append(H(L(language, key))).Append(":</strong> ")
                    .Append(value.ToString(CultureInfo.InvariantCulture)).AppendLine("</p>");
        }
    }

    private static string Scope(string scope, string language) => scope switch
    {
        "individual" => L(language, "applicationTest.scope.individual"),
        "level:Safe" => L(language, "applicationTest.level.safe"),
        "level:Competitive" => L(language, "applicationTest.level.competitive"),
        "level:Extreme" => L(language, "applicationTest.level.extreme"),
        _ => scope
    };

    private static string Status(TweakOutcomeStatus status, string language) =>
        L(language, $"tweakOutcome.status.{char.ToLowerInvariant(status.ToString()[0])}{status.ToString()[1..]}");

    private static string YesNo(bool value, string language) => YesNoText(value, language);
    private static string YesNoText(bool value, string language) => L(language, value ? "applicationTest.yes" : "applicationTest.no");
    private static string L(string language, string key) => Strings.In(language, key);
    private static string H(string value) => WebUtility.HtmlEncode(value);
    private static string EscapeMarkdown(string value) => value.Replace("|", "\\|", StringComparison.Ordinal)
        .Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
}

internal static class ApplicationTestReportStore
{
    internal static ApplicationTestReportArchive CreateSafeArchive(ApplicationTestReport report, RunReport runReport,
        IEnumerable<string>? privateValues = null)
    {
        var values = privateValues?.ToArray() ?? ApplicationTestReportPrivacyRedactor.PrivateValues();
        return new(1, ApplicationTestReportPrivacyRedactor.Redact(report, values),
            RunReportPrivacyRedactor.Redact(runReport, values));
    }

    internal static SavedApplicationTestReport Save(ApplicationTestReport report, RunReport runReport,
        DateTimeOffset startedAt, string preferredDirectory, string fallbackDirectory, IActionLog log)
    {
        var archive = CreateSafeArchive(report, runReport);
        try
        {
            return SaveToDirectory(archive, startedAt, preferredDirectory, log);
        }
        catch (UnauthorizedAccessException) when (!Path.GetFullPath(preferredDirectory).Equals(
            Path.GetFullPath(fallbackDirectory), StringComparison.OrdinalIgnoreCase))
        {
            log.Warning(Strings.T("runReport.saveFallback", fallbackDirectory));
            return SaveToDirectory(archive, startedAt, fallbackDirectory, log);
        }
    }

    private static SavedApplicationTestReport SaveToDirectory(ApplicationTestReportArchive archive,
        DateTimeOffset startedAt, string directory, IActionLog log)
    {
        Directory.CreateDirectory(directory);
        var stem = $"application-test-{startedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture)}-{Guid.NewGuid():N}";
        var files = new ApplicationTestReportFiles(directory, Path.Combine(directory, stem + ".json"),
            Path.Combine(directory, stem + ".md"), Path.Combine(directory, stem + ".html"));
        var finalPaths = new[] { files.Json, files.Markdown, files.Html };
        var temporaryPaths = finalPaths.Select(path => path + ".tmp").ToArray();
        var contents = new[]
        {
            JsonSerializer.Serialize(archive, ReportStore.Json),
            ApplicationTestReportRenderer.Markdown(archive),
            ApplicationTestReportRenderer.Html(archive)
        };
        try
        {
            for (var index = 0; index < contents.Length; index++)
                File.WriteAllText(temporaryPaths[index], contents[index], new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            for (var index = 0; index < finalPaths.Length; index++)
                File.Move(temporaryPaths[index], finalPaths[index]);
        }
        catch
        {
            foreach (var path in finalPaths)
                if (File.Exists(path))
                    File.Delete(path);
            throw;
        }
        finally
        {
            foreach (var path in temporaryPaths)
                if (File.Exists(path))
                    File.Delete(path);
        }

        log.Info(Strings.T("applicationTest.reportSaved", directory));
        return new(archive, files);
    }
}
