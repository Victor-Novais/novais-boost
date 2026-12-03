using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class LaboratoryViewTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public LaboratoryViewTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    [Fact]
    public void RunReportsValidationAndUnknownScenarioErrors()
    {
        var terminal = new TestConsole();
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            Assert.Equal(2, LaboratoryView.Run(new(null, null, 5, false, "lab.missingScenario")));
            Assert.Contains(Strings.T("lab.missingScenario"), terminal.Output);

            terminal.Clear();
            Assert.Equal(2, LaboratoryView.Run(new("not-a-scenario", "Energia", 5, false, null)));
            Assert.Contains("not-a-scenario", terminal.Output);
            Assert.Contains(Strings.T("lab.unknownScenario", "not-a-scenario"), terminal.Output);
        }
        finally
        {
            AnsiConsole.Console = previous;
        }
    }

    [Fact]
    public void JsonPlanIsReadOnlyAndIncludesBlockedValidationPrerequisites()
    {
        using var output = new StringWriter(System.Globalization.CultureInfo.InvariantCulture);
        var previous = Console.Out;
        Console.SetOut(output);
        try
        {
            var exit = LaboratoryView.Run(new("CS2-DEMO", "Energia", 4, true, null));
            Assert.Equal(0, exit);

            using var json = JsonDocument.Parse(output.ToString());
            var root = json.RootElement;
            Assert.Equal("cs2-demo", root.GetProperty("id").GetString());
            Assert.Equal("Energia", root.GetProperty("group").GetString());
            Assert.Equal(4, root.GetProperty("rounds").GetInt32());
            Assert.Equal("read-only plan; applying a group still requires the normal backup, review and confirmation flow",
                root.GetProperty("safety").GetString());
            Assert.Equal(new[] { "P-01 VM/snapshot for reversibility", "P-03 real hardware for measured promotion" },
                root.GetProperty("blockedBy").EnumerateArray().Select(value => value.GetString()).ToArray());
        }
        finally
        {
            Console.SetOut(previous);
        }
    }

    [Fact]
    public void HumanPlanShowsScenarioAndReadOnlySafetyMessage()
    {
        var terminal = new TestConsole().Width(160);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            Assert.Equal(0, LaboratoryView.Run(new("cs2-demo", "Energia", 3, false, null)));
            Assert.Contains("Counter-Strike 2", terminal.Output);
            Assert.Contains("3 × antes/depois", terminal.Output);
            Assert.Contains("Energia", terminal.Output);
            Assert.Contains(Strings.T("lab.blocked"), terminal.Output);
        }
        finally
        {
            AnsiConsole.Console = previous;
        }
    }

    [Fact]
    public void ParseUsesDefaultsAndRejectsFlagsWithoutValues()
    {
        var defaults = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia"], false);
        Assert.Equal(5, defaults.Rounds);
        Assert.Null(defaults.ErrorKey);

        var missingGroupValue = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "--rodadas", "5"], false);
        Assert.Null(missingGroupValue.Group);
        Assert.Equal("lab.missingGroup", missingGroupValue.ErrorKey);

        var badRounds = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia", "--rodadas", "five"], false);
        Assert.Equal(-1, badRounds.Rounds);
        Assert.Equal("lab.badRounds", badRounds.ErrorKey);

        var tooManyRounds = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia", "--rodadas", "6"], false);
        Assert.Equal("lab.badRounds", tooManyRounds.ErrorKey);

        var maximumRounds = LaboratoryOptions.Parse(["--laboratorio", "cs2-demo", "--grupo", "Energia", "--rodadas", "5"], false);
        Assert.Null(maximumRounds.ErrorKey);
    }
}
