using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class BetaInvitationCommandTests
{
    [Fact]
    public void ImportStoresOnlyTheHttpsEndpointAndCodeAndResetsConsent()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        const string previousEndpoint = "https://example.invalid/old";
        new AppSettings(Beta: new BetaSettings(PcName: "Meu PC", InstallationId: Guid.NewGuid().ToString("D"), Enabled: true,
            Prompted: true, Endpoint: previousEndpoint, Code: "old-beta-code", ConsentEndpoint: previousEndpoint)).Save(fixture.Directory);
        var invitePath = Path.Combine(fixture.Directory, "invite.json");
        File.WriteAllText(invitePath, """{"endpoint":"https://example.invalid/new","code":"fake-beta-code"}""");

        var imported = BetaInvitationCommand.ImportFile(invitePath, app);
        var beta = app.Settings.BetaOrDefault;

        Assert.Equal("https://example.invalid/new", imported.Endpoint);
        Assert.Equal("fake-beta-code", imported.Code);
        Assert.False(beta.Enabled);
        Assert.False(beta.Prompted);
        Assert.Null(beta.ConsentEndpoint);
        Assert.Equal("Meu PC", beta.PcName);
        Assert.False(BetaConsentGate.IsAllowed(app.Settings));
    }

    [Fact]
    public void InvalidOrOversizedInviteDoesNotChangeSettings()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var before = new AppSettings(Beta: new BetaSettings(PcName: "Meu PC")).Serialize();
        AppSettings.Parse(before).Save(fixture.Directory);
        var invalidPath = Path.Combine(fixture.Directory, "invalid.json");
        File.WriteAllText(invalidPath, """{"endpoint":"http://example.invalid","code":"fake-beta-code"}""");
        Assert.Throws<InvalidDataException>(() => BetaInvitationCommand.ImportFile(invalidPath, app));
        Assert.Equal(before, app.Settings.Serialize());

        var oversizedPath = Path.Combine(fixture.Directory, "oversized.json");
        File.WriteAllText(oversizedPath, new string('x', 16 * 1024 + 1));
        Assert.Throws<InvalidDataException>(() => BetaInvitationCommand.ImportFile(oversizedPath, app));
        Assert.Equal(before, app.Settings.Serialize());
    }
}
