using System.Globalization;
using System.Text;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record RunReportFileSet(string Directory, string Json, string Markdown, string Html);

internal static class RunReportFileStore
{
    private static readonly string[] Extensions = [".json", ".md", ".html"];

    internal static RunReportFileSet SaveForApp(AppServices app, RunReport report, string preferredDirectory,
        string fallbackDirectory)
    {
        var files = Save(report, preferredDirectory, fallbackDirectory, app.Log);
        BetaReportQueue.Enqueue(app, report);
        return files;
    }

    internal static void UpdateForApp(AppServices app, RunReportFileSet files, RunReport report)
    {
        Update(files, report, app.Log);
        BetaReportQueue.UpdatePending(app, report);
    }

    public static RunReportFileSet Save(RunReport report, string preferredDirectory, string fallbackDirectory, IActionLog log)
    {
        var privateValues = new[]
        {
            Environment.UserName,
            Environment.MachineName,
            Environment.UserDomainName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        };
        var safeReport = RunReportPrivacyRedactor.Redact(report, privateValues);
        try
        {
            return SaveToDirectory(safeReport, preferredDirectory, log);
        }
        catch (UnauthorizedAccessException) when (!Path.GetFullPath(preferredDirectory).Equals(
            Path.GetFullPath(fallbackDirectory), StringComparison.OrdinalIgnoreCase))
        {
            log.Warning(Strings.T("runReport.saveFallback", fallbackDirectory));
            return SaveToDirectory(safeReport, fallbackDirectory, log);
        }
    }

    /// <summary>Shows where the report was saved and then offers to send it to the beta receiver right away.</summary>
    internal static void ShowSavedAndOfferBeta(AppServices app, RunReportFileSet files)
    {
        ShowSaved(files);
        BetaReportQueue.OfferAfterRun(app);
    }

    public static void ShowSaved(RunReportFileSet files) =>
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("runReport.saved", files.Directory)));

    public static void Update(RunReportFileSet files, RunReport report, IActionLog log)
    {
        var safeReport = RunReportPrivacyRedactor.Redact(report, new[]
        {
            Environment.UserName,
            Environment.MachineName,
            Environment.UserDomainName,
            Environment.GetFolderPath(Environment.SpecialFolder.UserProfile)
        });
        WriteAtomic(files.Json, RunReportJson.Serialize(safeReport));
        WriteAtomic(files.Markdown, RunReportRenderer.Markdown(safeReport));
        WriteAtomic(files.Html, RunReportRenderer.Html(safeReport));
        log.Info(Strings.T("runReport.saved", files.Directory));
    }

    private static RunReportFileSet SaveToDirectory(RunReport report, string directory, IActionLog log)
    {
        Directory.CreateDirectory(directory);
        var timestamp = report.Identification.StartedAt.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture);
        var name = FileName(report.Identification.PcName);
        var stem = UniqueStem(directory, $"{timestamp}-{name}");
        var paths = new RunReportFileSet(directory,
            Path.Combine(directory, stem + ".json"),
            Path.Combine(directory, stem + ".md"),
            Path.Combine(directory, stem + ".html"));
        var temporary = new[] { paths.Json, paths.Markdown, paths.Html }
            .Select(path => path + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp").ToArray();
        try
        {
            File.WriteAllText(temporary[0], RunReportJson.Serialize(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.WriteAllText(temporary[1], RunReportRenderer.Markdown(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.WriteAllText(temporary[2], RunReportRenderer.Html(report), new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporary[0], paths.Json);
            File.Move(temporary[1], paths.Markdown);
            File.Move(temporary[2], paths.Html);
        }
        finally
        {
            foreach (var path in temporary)
                if (File.Exists(path))
                    File.Delete(path);
        }

        log.Info(Strings.T("runReport.saved", paths.Directory));
        return paths;
    }

    private static void WriteAtomic(string path, string contents)
    {
        var temporary = path + "." + Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture) + ".tmp";
        try
        {
            File.WriteAllText(temporary, contents, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    private static string UniqueStem(string directory, string baseName)
    {
        for (var suffix = 0; ; suffix++)
        {
            var stem = suffix == 0 ? baseName : $"{baseName}-{suffix + 1}";
            if (Extensions.All(extension => !File.Exists(Path.Combine(directory, stem + extension))))
                return stem;
        }
    }

    private static string FileName(string? value)
    {
        var builder = new StringBuilder();
        var previousSeparator = false;
        foreach (var character in value ?? "")
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(character);
                previousSeparator = false;
            }
            else if (char.IsWhiteSpace(character) || character is '-' or '_')
            {
                if (builder.Length > 0 && !previousSeparator)
                    builder.Append('-');
                previousSeparator = true;
            }
        }

        var name = builder.ToString().Trim('-');
        if (name.Length > 48)
            name = name[..48].TrimEnd('-');
        return name.Length == 0 ? "execucao" : name;
    }
}
