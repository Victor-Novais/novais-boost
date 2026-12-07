using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class BetaReadinessTests
{
    private const string Endpoint = "https://example.invalid/receiver";
    private const string Code = "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789_-AbCd";

    private static AppSettings With(BetaSettings beta) => new(Beta: beta);

    [Fact]
    public void ReportsTheFirstMissingStepInTheOrderATesterMeetsThem()
    {
        var id = Guid.NewGuid().ToString("D");
        Assert.True(BetaInvitation.IsValidCode(Code));
        Assert.Equal(BetaReadinessState.NoInvitation, BetaReadiness.Check(new AppSettings()));
        Assert.Equal(BetaReadinessState.InvalidInvitation, BetaReadiness.Check(With(new(Endpoint: "http://example.invalid", Code: Code))));
        Assert.Equal(BetaReadinessState.ConsentNotAsked, BetaReadiness.Check(With(new(Endpoint: Endpoint, Code: Code))));
        Assert.Equal(BetaReadinessState.ConsentDeclined,
            BetaReadiness.Check(With(new(Endpoint: Endpoint, Code: Code, Prompted: true, Enabled: false))));
        Assert.Equal(BetaReadinessState.ConsentForAnotherReceiver, BetaReadiness.Check(With(new(Endpoint: Endpoint, Code: Code,
            Prompted: true, Enabled: true, ConsentEndpoint: "https://example.invalid/old"))));
        Assert.Equal(BetaReadinessState.MissingPcName, BetaReadiness.Check(With(new(Endpoint: Endpoint, Code: Code,
            Prompted: true, Enabled: true, ConsentEndpoint: Endpoint))));
        Assert.Equal(BetaReadinessState.MissingInstallationId, BetaReadiness.Check(With(new("Meu PC", "abc", Endpoint: Endpoint,
            Code: Code, Prompted: true, Enabled: true, ConsentEndpoint: Endpoint))));
        var ready = With(new("Meu PC", id, Endpoint: Endpoint, Code: Code, Prompted: true, Enabled: true, ConsentEndpoint: Endpoint));
        Assert.Equal(BetaReadinessState.Ready, BetaReadiness.Check(ready));
        Assert.True(BetaConsentGate.IsAllowed(ready));
    }

    [Fact]
    public void EveryStateHasTextInBothLanguages()
    {
        foreach (var state in Enum.GetValues<BetaReadinessState>())
        {
            var key = BetaReadiness.TextKey(state);
            Assert.NotEqual(key, Strings.In("pt-BR", key));
            Assert.NotEqual(key, Strings.In("en-US", key));
        }
    }
}

public sealed class BuiltInBetaInvitationTests
{
    private const string Endpoint = "https://example.invalid/receiver";
    private const string Code = "AbCdEfGhIjKlMnOpQrStUvWxYz0123456789_-AbCd";

    [Fact]
    public void BuiltInReceiverIsOnlyUsedWhenBothValuesAreValid()
    {
        Assert.NotNull(BetaInvitation.FromBuiltIn(Endpoint, Code));
        Assert.Null(BetaInvitation.FromBuiltIn(null, Code));
        Assert.Null(BetaInvitation.FromBuiltIn(Endpoint, null));
        Assert.Null(BetaInvitation.FromBuiltIn("http://example.invalid/receiver", Code));
        Assert.Null(BetaInvitation.FromBuiltIn(Endpoint, "has spaces"));
    }

    [Fact]
    public void BuiltInReceiverFillsAnEmptyPcButNeverReplacesAnInvitationOrAnAnswer()
    {
        var builtIn = BetaInvitation.FromBuiltIn(Endpoint, Code);
        var empty = new AppSettings(Beta: new BetaSettings("Meu PC", Guid.NewGuid().ToString("D")));

        var applied = Assert.IsType<AppSettings>(BetaInvitation.WithBuiltIn(empty, builtIn));
        Assert.Equal(Endpoint, applied.BetaOrDefault.Endpoint);
        Assert.Equal(Code, applied.BetaOrDefault.Code);
        Assert.False(applied.BetaOrDefault.Enabled);
        Assert.Equal(BetaReadinessState.ConsentNotAsked, BetaReadiness.Check(applied));

        Assert.Null(BetaInvitation.WithBuiltIn(empty, null));
        Assert.Null(BetaInvitation.WithBuiltIn(new AppSettings(Beta: new BetaSettings(Endpoint: "https://example.invalid/other",
            Code: Code)), builtIn));
        Assert.Null(BetaInvitation.WithBuiltIn(new AppSettings(Beta: new BetaSettings(Prompted: true)), builtIn));
    }
}
