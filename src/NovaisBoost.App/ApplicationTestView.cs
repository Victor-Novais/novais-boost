using System.Diagnostics;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class ApplicationTestView
{
    internal static int Run(AppServices app, bool json, string reportsDirectory, string fallbackReportsDirectory)
    {
        var startedAt = DateTimeOffset.Now;
        var timer = Stopwatch.StartNew();
        var tweaks = app.AllTweaks;
        var report = new ApplicationTestRunner(new TweakEngineApplicationTestOperations(app)).Run(tweaks);
        timer.Stop();
        var definitions = tweaks.GroupBy(tweak => tweak.Id, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        var results = report.Results.Select(row => new RunReportTweakResult(row.Name,
            new TweakOutcome(row.TweakId, row.ApplyStatus, Error: row.Error),
            definitions.GetValueOrDefault(row.TweakId)?.RequiresReboot == true)).ToArray();
        var plan = new RunReportPlan(
            report.Results.Where(row => row.Scope == "individual").DistinctBy(row => row.TweakId, StringComparer.Ordinal)
                .Select(row => new RunReportPlannedTweak(row.TweakId, row.Name)).ToArray(), []);
        var runReport = RunReportFactory.Create(app, startedAt, timer.Elapsed, RunReportMode.Apply,
            planOverride: plan, tweakResultsOverride: results,
            notMeasuredReason: Strings.T("runReport.value.notMeasured"));
        var hasBackup = report.Results.Any(row => row.BackupCreated);
        runReport = runReport with
        {
            Protection = new RunReportProtection(hasBackup ? true : null,
                hasBackup ? null : Strings.T("applicationTest.noTestBackup"), null, null)
        };
        var saved = ApplicationTestReportStore.Save(report, runReport, startedAt,
            reportsDirectory, fallbackReportsDirectory, app.Log);
        if (json)
        {
            ReadOnlyCommand.WriteJson(Console.Out, new { files = saved.Files, report = saved.Report });
        }
        else
        {
            var message = report.Complete
                ? Strings.T("applicationTest.completed", report.IndividualResultsKnown, report.CatalogAdjustments,
                    report.IndividuallyRevertedClean)
                : Strings.T("applicationTest.incomplete");
            AnsiConsole.MarkupLine(Markup.Escape(message));
            AnsiConsole.MarkupLine(Markup.Escape(Strings.T("applicationTest.reportSaved", saved.Files.Directory)));
        }

        var allTrialsPassed = report.Results.All(row =>
            (row.ApplyStatus is TweakOutcomeStatus.AppliedVerified or TweakOutcomeStatus.AlreadySet) &&
            row.ReadVerified && row.RevertedClean);
        return report.Complete && report.IndividualResultsKnown == report.CatalogAdjustments &&
            report.IndividuallyRevertedClean == report.CatalogAdjustments && allTrialsPassed ? 0 : 1;
    }
}
