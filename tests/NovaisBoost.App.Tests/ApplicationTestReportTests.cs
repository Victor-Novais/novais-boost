using System.Text.Json;
using System.Text.RegularExpressions;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class ApplicationTestReportTests
{
    [Fact]
    public void SavedReportContainsTwelveStandardSectionsAndTheSpecialResultsTableInAllFormats()
    {
        var previousLanguage = Strings.Language;
        Strings.Use("pt-BR");
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var saved = ApplicationTestReportStore.Save(Report(), RunReport(), DateTimeOffset.UnixEpoch,
                directory.FullName, directory.FullName, new NullLog());

            Assert.True(File.Exists(saved.Files.Json));
            Assert.True(File.Exists(saved.Files.Markdown));
            Assert.True(File.Exists(saved.Files.Html));

            var markdown = File.ReadAllText(saved.Files.Markdown);
            Assert.Equal(13, Regex.Count(markdown, "^## ", RegexOptions.Multiline));
            Assert.Contains("## Aplicação completa", markdown, StringComparison.Ordinal);
            Assert.Contains("Ajuste individual", markdown, StringComparison.Ordinal);
            Assert.Contains("Revertido sem diferença", markdown, StringComparison.Ordinal);

            var html = File.ReadAllText(saved.Files.Html);
            Assert.Contains("<table style=\"border-collapse:collapse;width:100%\">", html, StringComparison.Ordinal);
            Assert.Contains("&lt;GPU | Casa&gt;", html, StringComparison.Ordinal);
            Assert.DoesNotContain("<GPU | Casa>", html, StringComparison.Ordinal);

            using var json = JsonDocument.Parse(File.ReadAllText(saved.Files.Json));
            var runReport = json.RootElement.GetProperty("runReport");
            foreach (var section in new[]
            {
                "identification", "hardwareAndSystem", "diagnosisBefore", "plan", "protection", "tweakResults",
                "repairs", "diagnosisAfter", "measurement", "errorsAndWarnings", "testerOpinion", "consent"
            })
                Assert.True(runReport.TryGetProperty(section, out _), $"Missing run report section '{section}'.");
            Assert.Equal("one", json.RootElement.GetProperty("applicationTest").GetProperty("results")[0]
                .GetProperty("tweakId").GetString());
        }
        finally
        {
            directory.Delete(recursive: true);
            Strings.Use(previousLanguage);
        }
    }

    [Fact]
    public void SafeArchiveRedactsDirtyIdentifiersFromBothTheTableAndTheRunReport()
    {
        const string dirty = "username: privateuser MachineName: LABBOX serial: ABCD1234 " +
            "00:11:22:33:44:55 192.168.10.12 test@private.net C:\\Users\\privateuser\\Desktop\\capture.etl";
        var report = Report() with
        {
            Results = [Report().Results[0] with { Name = dirty, Error = dirty }]
        };
        var runReport = RunReport() with
        {
            TweakResults = [new RunReportTweakResult(dirty,
                new TweakOutcome("one", TweakOutcomeStatus.Failed, Error: dirty), false)],
            ErrorsAndWarnings = new RunReportErrorsAndWarnings([new RunReportError("apply", dirty)], [], [])
        };

        var archive = ApplicationTestReportStore.CreateSafeArchive(report, runReport, ["privateuser", "LABBOX"]);
        var json = JsonSerializer.Serialize(archive, ReportStore.Json);

        foreach (var secret in new[]
        {
            "privateuser", "LABBOX", "ABCD1234", "00:11:22:33:44:55", "192.168.10.12", "test@private.net",
            "C:\\Users\\privateuser"
        })
            Assert.DoesNotContain(secret, json, StringComparison.OrdinalIgnoreCase);
    }

    private static ApplicationTestReport Report() => new(
        [new ApplicationTestRow("individual", "one", "<GPU | Casa>", TweakOutcomeStatus.AppliedVerified,
            true, true, true, true)], true, 1, 1, 1);

    private static RunReport RunReport() => new()
    {
        Identification = new(null, null, "test", DateTimeOffset.UnixEpoch, TimeSpan.Zero,
            RunReportMode.Apply, null, null, null),
        HardwareAndSystem = new(null, [], null, null, null, null, [], [], null, null, null, null, null, null, []),
        DiagnosisBefore = new(null, [], [], [], [], []),
        Plan = new([], []),
        Protection = new(null, null, null, null),
        Repairs = new([]),
        DiagnosisAfter = new(null, [], [], [], [], []),
        Measurement = new("not measured"),
        ErrorsAndWarnings = new([], [], []),
        TesterOpinion = new(null, null),
        Consent = new(null, [], null, null)
    };
}
