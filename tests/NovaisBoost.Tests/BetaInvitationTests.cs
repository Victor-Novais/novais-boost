using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class BetaInvitationTests
{
    [Fact]
    public void ParsesOnlyHttpsReceiverUrlsAndStoresTheCodeSeparately()
    {
        var invitation = BetaInvitation.Parse("""{"server":"https://example.invalid/receiver/","code":"fake-beta-code_7"}""");

        Assert.Equal("https://example.invalid/receiver/", invitation.Endpoint);
        Assert.Equal("fake-beta-code_7", invitation.Code);
        var settings = AppSettings.Parse((AppSettings.Default with { Beta = new BetaSettings(Endpoint: invitation.Endpoint, Code: invitation.Code) }).Serialize());
        Assert.False(settings.BetaOrDefault.Enabled);
        Assert.Null(settings.BetaOrDefault.ConsentEndpoint);
    }

    [Theory]
    [InlineData("http://example.invalid/receiver", "fake-beta-code")]
    [InlineData("https://user:pass@example.invalid/receiver", "fake-beta-code")]
    [InlineData("https://example.invalid/receiver?token=secret", "fake-beta-code")]
    [InlineData("https://example.invalid/receiver#fragment", "fake-beta-code")]
    [InlineData("https://example.invalid/receiver", "")]
    [InlineData("https://example.invalid/receiver", "code with spaces")]
    public void RejectsUnsafeOrMalformedInvitationValues(string server, string code)
    {
        var json = System.Text.Json.JsonSerializer.Serialize(new { server, code });
        Assert.Throws<InvalidDataException>(() => BetaInvitation.Parse(json));
    }

    [Theory]
    [InlineData("""{"server":"https://example.invalid","code":"fake-beta-code","googleCredential":"not-accepted"}""")]
    [InlineData("""{"server":"https://example.invalid","server":"https://example.invalid/other","code":"fake-beta-code"}""")]
    [InlineData("""{"endpoint":"https://example.invalid","code":"fake-beta-code"}""")]
    [InlineData("[]")]
    public void InvitationSchemaAcceptsOnlyOneEndpointAndOneCode(string json) =>
        Assert.Throws<InvalidDataException>(() => BetaInvitation.Parse(json));

    [Fact]
    public void DisabledConsentNeverRunsTheNetworkAction()
    {
        var calls = 0;
        var settings = AppSettings.Default with
        {
            Beta = new BetaSettings(Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code")
        };

        Assert.False(BetaConsentGate.RunIfAllowed(settings, () => calls++));
        Assert.Equal(0, calls);
    }

    [Fact]
    public void EnabledConsentOnlyAllowsTheReceiverThatWasShownToTheTester()
    {
        var calls = 0;
        const string endpoint = "https://example.invalid/receiver";
        var settings = AppSettings.Default with
        {
            Beta = new BetaSettings(Enabled: true, Prompted: true, Endpoint: endpoint, Code: "fake-beta-code", ConsentEndpoint: endpoint)
        };

        Assert.True(BetaConsentGate.RunIfAllowed(settings, () => calls++));
        Assert.Equal(1, calls);
        Assert.False(BetaConsentGate.IsAllowed(settings with { Beta = settings.BetaOrDefault with { ConsentEndpoint = "https://example.invalid/other" } }));
    }

    [Fact]
    public void RetiredAppsScriptReceiverNeverPassesTheConsentGate()
    {
        const string server = "https://script.google.com/macros/s/fake/exec";
        var settings = AppSettings.Default with
        {
            Beta = new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Enabled: true, Prompted: true,
                server, "fake-beta-code", ConsentEndpoint: server)
        };

        Assert.True(BetaInvitation.IsLegacyAppsScriptEndpoint(server));
        Assert.False(BetaConsentGate.IsAllowed(settings));
    }

    [Fact]
    public void SettingsCannotEnableBetaWithoutConsentBoundToAConfiguredInvite()
    {
        var invalid = AppSettings.Default with { Beta = new BetaSettings(Enabled: true, Prompted: true) };
        Assert.Throws<InvalidDataException>(() => AppSettings.Parse(invalid.Serialize()));
    }
}
