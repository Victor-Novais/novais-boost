using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>F39.1: terms → diagnosis → recommended plan → review → apply → prove, with at most <see cref="GuidedSetup.MaxDecisions"/> questions.</summary>
internal static class GuidedSetupView
{
    /// <returns>true when the assistant ran to its end (even if the user declined to apply or prove).</returns>
    internal static bool Run(AppServices app, ConsoleUi ui, bool redirected, bool force = false) =>
        Run(app, ui, redirected, force, ConsoleUi.Confirm, () => DiagnosticView.Run(app), () => new ProofView(app, ui).Run());

    internal static bool Run(AppServices app, ConsoleUi ui, bool redirected, bool force, Func<string, bool> confirm, Action diagnosis, Action prove)
    {
        if (redirected || !force && !GuidedSetup.ShouldOffer(app.Settings))
            return false;
        AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(Strings.T("guided.title"))}[/]").RuleStyle("#A855F7").LeftJustified());
        AnsiConsole.MarkupLine(Markup.Escape(Strings.T("guided.intro", GuidedSetup.Decisions)));
        for (var index = 0; index < GuidedSetup.Steps.Count; index++)
        {
            var step = GuidedSetup.Steps[index];
            var marker = GuidedSetup.IsDecision(step) ? Strings.T("guided.decision") : Strings.T("guided.automatic");
            AnsiConsole.MarkupLine($"  {index + 1}. {Markup.Escape(Strings.T("guided.step." + step.ToString().ToLowerInvariant()))} [grey]({Markup.Escape(marker)})[/]");
        }
        AnsiConsole.WriteLine();

        AnsiConsole.MarkupLine($"[bold #C084FC]{Markup.Escape(Strings.T("guided.step.diagnosis"))}[/]");
        diagnosis();
        AnsiConsole.MarkupLine($"[bold #C084FC]{Markup.Escape(Strings.T("guided.step.recommendation"))}[/]");
        var results = ui.ApplyRecommended(confirm);
        if (results.Count > 0 && confirm(Strings.T("guided.proveAsk")))
            prove();
        else if (results.Count > 0)
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("guided.proveLater"))}[/]");
        (app.Settings with { GuidedSetupDone = true }).Save(app.DataDirectory);
        app.Log.Info("Assistente do primeiro uso concluído.");
        AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("guided.done"))}[/]");
        return true;
    }
}
