using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class ExplainViewTests : IDisposable
{
    private readonly string _language = Strings.Language;
    private static readonly IReadOnlyList<TweakDefinition> Tweaks = TweakCatalog.LoadEmbedded();
    private static readonly IReadOnlyList<TweakDefinition> Repairs = Core.Repairs.All("26200");
    private static readonly MetricCatalog Catalog = MetricCatalog.LoadEmbedded();

    public ExplainViewTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    private static (int Code, string Screen, string Json) Run(string? id, bool json)
    {
        using var terminal = new TestConsole().Width(200);
        var previousConsole = AnsiConsole.Console;
        var previousOut = Console.Out;
        using var writer = new StringWriter();
        AnsiConsole.Console = terminal;
        Console.SetOut(writer);
        try
        {
            var code = ExplainView.Run(id, json, Tweaks, Repairs, Catalog, null);
            return (code, terminal.Output, writer.ToString());
        }
        finally
        {
            AnsiConsole.Console = previousConsole;
            Console.SetOut(previousOut);
        }
    }

    [Fact]
    public void ExplainingATweakShowsWhatItDoesWhereItComesFromAndHowToUndoIt()
    {
        var (code, screen, _) = Run("repair-uac", false);
        Assert.Equal(0, code);
        Assert.Contains("repair-uac", screen);
        Assert.Contains("EnableLUA", screen);
        Assert.Contains("learn.microsoft.com", screen);
        Assert.Contains(Strings.T("explain.field.undo"), screen);
        Assert.Contains(Strings.T("explain.reversal.repair"), screen);
    }

    [Fact]
    public void ExplainingAMetricNeverOffersToChangeAnything()
    {
        var (code, screen, _) = Run("FR-07", false);
        Assert.Equal(0, code);
        Assert.Contains(Strings.T("explain.reversal.metric"), screen);
        Assert.Contains(Strings.T("explain.field.collector"), screen);
        Assert.DoesNotContain(Strings.T("explain.noSource"), screen);
    }

    [Fact]
    public void UnknownIdExitsWithTwoAndSuggestsSimilarOnes()
    {
        var (code, screen, _) = Run("hags", false);
        Assert.Equal(2, code);
        Assert.Contains(Strings.T("explain.unknown", "hags"), screen);
        Assert.Contains("hags-on", screen);

        var (jsonCode, _, json) = Run("hags", true);
        Assert.Equal(2, jsonCode);
        Assert.Contains("\"suggestions\"", json);
    }

    [Fact]
    public void WithoutAnIdTheListGroupsEveryExplainableItemAndJsonListsAll()
    {
        var (code, screen, _) = Run(null, false);
        Assert.Equal(0, code);
        Assert.Contains(Strings.T("explain.listTitle"), screen);
        Assert.Contains("hags-on", screen);
        Assert.Contains("FR-07", screen);

        var (_, _, json) = Run(null, true);
        using var document = System.Text.Json.JsonDocument.Parse(json);
        Assert.Equal(Tweaks.Count + Repairs.Count + Catalog.Entries.Count, document.RootElement.GetArrayLength());
    }

    [Fact]
    public void ExplainIdIsTheWordAfterTheFlagAndNullWhenMissing()
    {
        Assert.Equal("hags-on", ReadOnlyCommand.ExplainId(["--explicar", "hags-on"]));
        Assert.Null(ReadOnlyCommand.ExplainId(["--explicar"]));
        Assert.Null(ReadOnlyCommand.ExplainId(["--explicar", "--json"]));
    }
}
