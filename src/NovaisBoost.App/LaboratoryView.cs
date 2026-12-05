using System.Globalization;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record LaboratoryOptions(string? ScenarioId, string? Group, int Rounds, bool Json, string? ErrorKey)
{
    internal static LaboratoryOptions Parse(string[] args, bool json)
    {
        static string? Value(string[] values, string flag)
        {
            var index = Array.FindIndex(values, value => value.Equals(flag, StringComparison.OrdinalIgnoreCase));
            return index >= 0 && index + 1 < values.Length && !values[index + 1].StartsWith("--", StringComparison.Ordinal)
                ? values[index + 1] : null;
        }

        var scenario = Value(args, "--laboratorio");
        var group = Value(args, "--grupo");
        var roundsText = Value(args, "--rodadas");
        var rounds = roundsText is null ? 5 : int.TryParse(roundsText, NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) ? parsed : -1;
        var error = scenario is null ? "lab.missingScenario" : group is null ? "lab.missingGroup" : rounds is < BenchmarkSession.MinRounds or > BenchmarkSession.MaxRounds ? "lab.badRounds" : null;
        return new(scenario, group, rounds, json, error);
    }
}

/// <summary>F26.3/F26.4: deterministic laboratory plan. It never applies a tweak in the read-only command.</summary>
internal static class LaboratoryView
{
    internal static int Run(LaboratoryOptions options)
    {
        if (options.ErrorKey is { } error)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T(error))}[/]");
            return 2;
        }

        var scenario = DataCatalog.BenchScenarios().FirstOrDefault(item => item.Id.Equals(options.ScenarioId, StringComparison.OrdinalIgnoreCase));
        if (scenario is null)
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("lab.unknownScenario", options.ScenarioId!))}[/]");
            return 2;
        }

        var plan = new
        {
            scenario.Id, scenario.Game, scenario.Executable, scenario.Scene, scenario.DurationSeconds,
            scenario.WarmupSeconds, rounds = options.Rounds, group = options.Group,
            sides = new[] { "before", "after" },
            safety = "read-only plan; applying a group still requires the normal backup, review and confirmation flow",
            blockedBy = new[] { "P-01 VM/snapshot for reversibility", "P-03 real hardware for measured promotion" }
        };
        if (options.Json)
        {
            ReadOnlyCommand.WriteJson(Console.Out, plan);
            return 0;
        }

        AnsiConsole.Write(new Table().Border(TableBorder.Rounded).AddColumn("Campo").AddColumn("Valor")
            .AddRow("Cenário", Markup.Escape($"{scenario.Id} · {scenario.Game}"))
            .AddRow("Cena", Markup.Escape(scenario.Scene))
            .AddRow("Rodadas", options.Rounds.ToString(CultureInfo.InvariantCulture) + global::NovaisBoost.Core.Strings.T("legacy.a9d04c1274fa48bb"))
            .AddRow("Grupo", Markup.Escape(options.Group!))
            .AddRow("Segurança", Markup.Escape(global::NovaisBoost.Core.Strings.T("legacy.a2790530d81383dd"))));
        AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("lab.blocked"))}[/]");
        return 0;
    }
}
