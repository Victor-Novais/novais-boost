using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class BuiltInBetaMigrationTests
{
    private const string OldDriveReceiver = "https://script.google.com/macros/s/fake-receiver/exec";
    private const string NewServer = "https://api.example.invalid";

    [Fact]
    public void ReplacesTheDriveReceiverAndResetsAllConsentForTheNewServer()
    {
        using var fixture = new MenuFixture();
        var installationId = Guid.NewGuid().ToString("D");
        new AppSettings(
            ErrorReports: new ErrorReportSettings(Enabled: true, Endpoint: OldDriveReceiver),
            Community: new CommunitySettings(Enabled: true, Prompted: true, Endpoint: OldDriveReceiver),
            Beta: new BetaSettings("PC beta", installationId, Enabled: true, Prompted: true,
                OldDriveReceiver, "old-beta-code", OldDriveReceiver)).Save(fixture.Directory);
        var app = fixture.Create([]);
        var invitation = new BetaInvitation(NewServer, "new-beta-code");

        Assert.True(BuiltInBeta.Apply(app, invitation));

        var migrated = app.Settings;
        Assert.Equal(NewServer, migrated.BetaOrDefault.Endpoint);
        Assert.Equal("new-beta-code", migrated.BetaOrDefault.Code);
        Assert.Equal("PC beta", migrated.BetaOrDefault.PcName);
        Assert.Equal(installationId, migrated.BetaOrDefault.InstallationId);
        Assert.False(migrated.BetaOrDefault.Enabled);
        Assert.False(migrated.BetaOrDefault.Prompted);
        Assert.Null(migrated.BetaOrDefault.ConsentEndpoint);
        Assert.False(migrated.CommunityOrDefault.Enabled);
        Assert.False(migrated.CommunityOrDefault.Prompted);
        Assert.Null(migrated.CommunityOrDefault.Endpoint);
        Assert.False(migrated.ErrorReportsOrDefault.Enabled);
        Assert.Null(migrated.ErrorReportsOrDefault.Endpoint);
        Assert.False(BetaConsentGate.IsAllowed(migrated));
    }

    [Fact]
    public void RemovesLegacyReceiverEvenWhenNoBuiltInServerIsAvailable()
    {
        using var fixture = new MenuFixture();
        new AppSettings(Beta: new BetaSettings("PC beta", Guid.NewGuid().ToString("D"), Enabled: true,
            Prompted: true, OldDriveReceiver, "old-beta-code", OldDriveReceiver)).Save(fixture.Directory);
        var app = fixture.Create([]);

        Assert.True(BuiltInBeta.Apply(app, builtIn: null));

        Assert.Null(app.Settings.BetaOrDefault.Endpoint);
        Assert.Null(app.Settings.BetaOrDefault.Code);
        Assert.False(app.Settings.BetaOrDefault.Enabled);
        Assert.False(app.Settings.BetaOrDefault.Prompted);
    }
}
