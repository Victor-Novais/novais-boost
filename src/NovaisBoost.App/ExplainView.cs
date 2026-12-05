using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>F39.2: "--explicar &lt;id&gt;" explains a tweak, repair, metric or guide; without an id it lists what can be explained. Read-only.</summary>
internal static class ExplainView
{
    internal static int Run(string? id, bool json, AppServices app) =>
        Run(id, json, app.AllTweaks, app.Repairs, MetricCatalog.LoadEmbedded(), app.LocalEvidence);

    internal static int Run(string? id, bool json, IReadOnlyList<TweakDefinition> tweaks, IReadOnlyList<TweakDefinition> repairs, MetricCatalog catalog,
        LocalEvidence? local)
    {
        var ids = Explainer.AllIds(tweaks, repairs, catalog);
        if (id is null)
        {
            if (json)
                ReadOnlyCommand.WriteJson(Console.Out, ids.Select(item => new { item.Id, kind = item.Kind }));
            else
                DrawList(ids);
            return 0;
        }
        if (Explainer.Find(id, tweaks, repairs, catalog, local) is not { } explanation)
        {
            var suggestions = Explainer.Suggest(id, ids.Select(item => item.Id));
            var message = Strings.T("explain.unknown", id) + (suggestions.Count > 0 ? " " + Strings.T("explain.didYouMean", string.Join(", ", suggestions)) : "");
            if (json)
                ReadOnlyCommand.WriteJson(Console.Out, new { error = message, suggestions });
            else
                AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(message)}[/]");
            return 2;
        }
        if (json)
            ReadOnlyCommand.WriteJson(Console.Out, explanation);
        else
            Draw(explanation);
        return 0;
    }

    internal static void Draw(Explanation explanation)
    {
        AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(explanation.Name)}[/] [grey]({Markup.Escape(explanation.Id)})[/]").RuleStyle("purple").LeftJustified());
        var table = new Table().Border(TableBorder.None).HideHeaders().AddColumn("k").AddColumn("v");
        void Row(string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
                table.AddRow($"[#C084FC]{Markup.Escape(Strings.T("explain.field." + key))}[/]", Markup.Escape(value));
        }
        Row("kind", Strings.T("explain.kind." + explanation.Kind.ToString().ToLowerInvariant()));
        Row("what", explanation.Description);
        Row("category", explanation.Category);
        Row("evidence", Strings.T("explain.evidence." + explanation.Evidence));
        Row("local", explanation.LocalResult);
        Row("source", explanation.Source?.AbsoluteUri ?? (explanation.Kind is ExplanationKind.Tweak or ExplanationKind.Repair ? Strings.T("explain.noSource") : null));
        Row("sources", explanation.AdditionalSources is { Count: > 0 } sources ? string.Join(Environment.NewLine, sources.Select(source => source.AbsoluteUri)) : null);
        Row("risk", explanation.Risk);
        Row("reboot", explanation.RequiresReboot is { } reboot ? Strings.T(reboot ? "explain.yes" : "explain.no") : null);
        Row("compat", explanation.Compatibility);
        Row("unit", explanation.Unit);
        Row("collector", explanation.Collector);
        Row(explanation.Evidence == "declared" ? "reason" : "whenEmpty", explanation.Reason);
        Row(explanation.Kind == ExplanationKind.Metric ? "reads" : "touches", string.Join("; ", explanation.Touches));
        Row("undo", explanation.Reversal);
        AnsiConsole.Write(table);
    }

    private static void DrawList(IReadOnlyList<(string Id, ExplanationKind Kind)> ids)
    {
        AnsiConsole.MarkupLine($"[bold]{Markup.Escape(Strings.T("explain.listTitle"))}[/]");
        foreach (var group in ids.GroupBy(item => item.Kind))
            AnsiConsole.MarkupLine($"[#C084FC]{Markup.Escape(Strings.T("explain.kind." + group.Key.ToString().ToLowerInvariant()))}[/] ({group.Count()}): " +
                Markup.Escape(string.Join(", ", group.Select(item => item.Id))));
    }
}
