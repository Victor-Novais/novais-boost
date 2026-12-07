using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class ApplicationTestView
{
    internal static int Run(AppServices app, bool json)
    {
        var report = new ApplicationTestRunner(new TweakEngineApplicationTestOperations(app)).Run(app.AllTweaks);
        if (json)
        {
            ReadOnlyCommand.WriteJson(Console.Out, report);
        }
        else
        {
            var message = report.Complete
                ? Strings.T("applicationTest.completed", report.IndividualResultsKnown, report.CatalogAdjustments,
                    report.IndividuallyRevertedClean)
                : Strings.T("applicationTest.incomplete");
            AnsiConsole.MarkupLine(Markup.Escape(message));
        }

        var allTrialsPassed = report.Results.All(row =>
            (row.ApplyStatus is TweakOutcomeStatus.AppliedVerified or TweakOutcomeStatus.AlreadySet) &&
            row.ReadVerified && row.RevertedClean);
        return report.Complete && report.IndividualResultsKnown == report.CatalogAdjustments &&
            report.IndividuallyRevertedClean == report.CatalogAdjustments && allTrialsPassed ? 0 : 1;
    }
}
