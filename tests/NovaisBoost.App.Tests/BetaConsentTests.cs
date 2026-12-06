using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BetaConsentTests
{
    [Fact]
    public void ConsentScreenShowsTheReceiverAndSavesAnExplicitChoice()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string endpoint = "https://example.invalid/receiver";
        new AppSettings(Beta: new BetaSettings(Endpoint: endpoint, Code: "fake-beta-code")).Save(fixture.Directory);
        var allowed = false;

        var output = ConsoleReviewTests.Draw(_ => allowed = FirstRun.OfferBeta(app, redirected: false, () => true), app, "");

        Assert.True(allowed);
        Assert.Contains(endpoint, output);
        var rendered = string.Join(' ', output.Replace('│', ' ').Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        var consentText = string.Join(' ', Strings.T("beta.consent.data").Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        Assert.Contains(consentText, rendered, StringComparison.Ordinal);
        Assert.Contains("MachineName", rendered, StringComparison.Ordinal);
        Assert.True(BetaConsentGate.IsAllowed(app.Settings));
        Assert.Equal(endpoint, app.Settings.BetaOrDefault.ConsentEndpoint);
    }

    [Fact]
    public void DecliningConsentKeepsTheInviteButDoesNotAllowSendingOrPromptAgain()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code")).Save(fixture.Directory);
        var confirmations = 0;

        Assert.False(FirstRun.OfferBeta(app, redirected: false, () => { confirmations++; return false; }));
        Assert.False(FirstRun.OfferBeta(app, redirected: false, () => { confirmations++; return true; }));

        Assert.Equal(1, confirmations);
        Assert.False(app.Settings.BetaOrDefault.Enabled);
        Assert.True(app.Settings.BetaOrDefault.Prompted);
        Assert.Null(app.Settings.BetaOrDefault.ConsentEndpoint);
        Assert.False(BetaConsentGate.IsAllowed(app.Settings));
    }

    [Fact]
    public void ConsentIsNotPromptedWithoutAnInvitationOrWithRedirectedInput()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var confirmations = 0;

        Assert.False(FirstRun.OfferBeta(app, redirected: false, () => { confirmations++; return true; }));
        new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code")).Save(fixture.Directory);
        Assert.False(FirstRun.OfferBeta(app, redirected: true, () => { confirmations++; return true; }));

        Assert.Equal(0, confirmations);
        Assert.False(app.Settings.BetaOrDefault.Prompted);
    }
}
