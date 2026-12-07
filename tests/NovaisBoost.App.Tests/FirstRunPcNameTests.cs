using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class FirstRunPcNameTests
{
    [Fact]
    public void FirstInteractiveRunSavesTheTrimmedNameSuppliedByTheTester()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A first tweak")]);
        var prompts = 0;

        Assert.True(FirstRun.EnsurePcName(app, redirected: false, () =>
        {
            prompts++;
            return "  Meu PC  ";
        }));

        Assert.Equal(1, prompts);
        Assert.Equal("Meu PC", AppSettings.Load(app.DataDirectory, new NullLog()).BetaOrDefault.PcName);
    }

    [Fact]
    public void RedirectedOrAlreadyNamedProfilesDoNotPrompt()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A first tweak")]);
        var prompts = 0;

        Assert.False(FirstRun.EnsurePcName(app, redirected: true, () => { prompts++; return "Meu PC"; }));
        (app.Settings with { Beta = new BetaSettings("Meu PC") }).Save(app.DataDirectory);
        Assert.False(FirstRun.EnsurePcName(app, redirected: false, () => { prompts++; return "Another PC"; }));
        Assert.Equal(0, prompts);
    }

    [Fact]
    public void InvalidPromptResultIsRejectedWithoutSaving()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A first tweak")]);

        Assert.Throws<InvalidOperationException>(() => FirstRun.EnsurePcName(app, redirected: false, () => "bad_name"));
        Assert.False(File.Exists(Path.Combine(app.DataDirectory, AppSettings.FileName)));
    }
}
