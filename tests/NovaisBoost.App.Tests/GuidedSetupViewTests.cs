using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class GuidedSetupViewTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public GuidedSetupViewTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    private static string Run(AppServices app, bool redirected, bool force, List<string> asked, bool answer, Action? diagnosis = null, Action? prove = null)
    {
        var ran = false;
        var text = ConsoleReviewTests.Draw(ui =>
            ran = GuidedSetupView.Run(app, ui, redirected, force, question => { asked.Add(question); return answer; }, diagnosis ?? (() => { }), prove ?? (() => { })), app, "");
        return (ran ? "ran:" : "skipped:") + text;
    }

    [Fact]
    public void AcceptingEverythingAppliesTheRecommendedPlanProvesItAndIsNotOfferedAgain()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A [Primeiro]")]);
        var asked = new List<string>();
        var diagnosed = 0;
        var proved = 0;
        var screen = Run(app, redirected: false, force: false, asked, answer: true, () => diagnosed++, () => proved++);

        Assert.StartsWith("ran:", screen, StringComparison.Ordinal);
        Assert.Equal([Strings.T("guided.applyAsk", 1), Strings.T("guided.proveAsk")], asked);
        Assert.True(asked.Count + 1 <= GuidedSetup.MaxDecisions);
        Assert.Equal((1, 1), (diagnosed, proved));
        Assert.Contains("write:first", fixture.Events);
        Assert.Contains(Strings.T("guided.done"), screen);
        Assert.Contains(Strings.T("guided.step.recommendation"), screen);
        Assert.True(AppSettings.Parse(File.ReadAllText(Path.Combine(app.DataDirectory, AppSettings.FileName))).GuidedSetupDone);
        Assert.False(GuidedSetup.ShouldOffer(app.Settings with { GuidedSetupDone = true }));
    }

    [Fact]
    public void DecliningThePlanChangesNothingSkipsTheProofAndStillClosesTheAssistant()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A [Primeiro]")]);
        var asked = new List<string>();
        var proved = 0;
        var screen = Run(app, redirected: false, force: false, asked, answer: false, prove: () => proved++);

        Assert.Equal([Strings.T("guided.applyAsk", 1)], asked);
        Assert.Equal(0, proved);
        Assert.DoesNotContain("write:first", fixture.Events);
        Assert.False(fixture.Values.ContainsKey("first"));
        Assert.Contains(Strings.T("guided.done"), screen);
        Assert.True(AppSettings.Parse(File.ReadAllText(Path.Combine(app.DataDirectory, AppSettings.FileName))).GuidedSetupDone);
    }

    [Fact]
    public void RedirectedInputOrAnAlreadyFinishedAssistantAsksNothing()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A [Primeiro]")]);
        var asked = new List<string>();
        Assert.StartsWith("skipped:", Run(app, redirected: true, force: true, asked, answer: true), StringComparison.Ordinal);
        Assert.Empty(asked);

        (app.Settings with { GuidedSetupDone = true }).Save(app.DataDirectory);
        var finished = fixture.Create([MenuFixture.Tweak("first", "A [Primeiro]")]);
        Assert.StartsWith("skipped:", Run(finished, redirected: false, force: false, asked, answer: true), StringComparison.Ordinal);
        Assert.Empty(asked);
        Assert.StartsWith("ran:", Run(finished, redirected: false, force: true, asked, answer: false), StringComparison.Ordinal);
    }

    [Fact]
    public void AlreadyAppliedPlanOnlyReportsItAndNeverAsksToProve()
    {
        using var fixture = new MenuFixture();
        var tweak = MenuFixture.Tweak("first", "A [Primeiro]");
        var app = fixture.Create([tweak]);
        Run(app, redirected: false, force: false, [], answer: true);
        var asked = new List<string>();
        var screen = Run(app, redirected: false, force: true, asked, answer: true);
        Assert.Empty(asked);
        Assert.Contains(Strings.T("guided.nothingToDo"), screen);
    }
}
