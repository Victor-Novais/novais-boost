using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class AntiCheatCatalogTests
{
    private static GameDefinition Game(string id) => DataCatalog.Games().Single(game => game.Id == id);
    private static InstalledGame Installed(string id, string? release = null) => new(Game(id), "game.exe", release);
    private static TweakDefinition VbsOff() => TweakCatalog.LoadEmbedded().Single(tweak => tweak.Id == "vbs-off");

    [Fact]
    public void AllCataloguedGamesHaveADocumentedCurrentAntiCheat()
    {
        var rows = DataCatalog.AntiCheatRules();
        Assert.All(DataCatalog.Games().Where(game => game.Id != "obs"), game =>
            Assert.NotEmpty(AntiCheatCatalog.Embedded.ForGame(game.Id)));
        Assert.All(rows, row =>
        {
            Assert.NotEmpty(row.Sources);
            Assert.NotNull(Game(row.GameId));
            Assert.NotEqual(default, row.CheckedOn);
        });
        Assert.Empty(AntiCheatCatalog.Embedded.ForGame("obs"));
        Assert.False(Game("cs2").ProtectedByAntiCheat);
        Assert.True(Game("apex").ProtectedByAntiCheat);
        Assert.True(Game("genshin").ProtectedByAntiCheat);
    }

    [Fact]
    public void TheApexSwitchAndDifferentCallOfDutyEditionsKeepTheirReleaseScope()
    {
        var catalog = AntiCheatCatalog.Embedded;
        Assert.Equal("EA Javelin", Assert.Single(catalog.ForGame("apex")).Product);
        Assert.Equal("EA Javelin", Assert.Single(catalog.ForGame("apex", "Unknown update")).Product);
        Assert.Equal("Easy Anti-Cheat", Assert.Single(catalog.ForGame("apex", "PC < 2026-09-29")).Product);
        Assert.Equal(SecurityRequirement.Conditional,
            Assert.Single(catalog.ForGame("cod", "Black Ops 7")).Requirements[SecurityFeature.Tpm2]);
        Assert.Equal(SecurityRequirement.Required,
            Assert.Single(catalog.ForGame("cod", "Warzone")).Requirements[SecurityFeature.Tpm2]);
    }

    [Fact]
    public void WarnsAboutMemoryIntegrityOnlyWhenApplicableAndKeepsOptionalServicesVisible()
    {
        var catalog = AntiCheatCatalog.Embedded;
        var tweak = VbsOff();
        Assert.Contains("VALORANT (Vanguard)", catalog.TweakWarning(tweak, [Installed("valorant")]));
        Assert.Contains("FACEIT", catalog.TweakWarning(tweak, [Installed("cs2")]));
        Assert.Null(catalog.TweakWarning(tweak, [Installed("battlefield-6")]));
        Assert.Null(catalog.TweakWarning(tweak, [Installed("apex")]));
        var legacy = new GameDefinition("fixture", "Fixture", ["game.exe"], "Vanguard", null, [], []);
        Assert.Contains("Fixture", catalog.TweakWarning(tweak, [new InstalledGame(legacy, "game.exe")]));
    }

    [Fact]
    public void FlagsMissingMetadataDuplicatesAndDatesThatNeedReview()
    {
        var row = DataCatalog.AntiCheatRules()[0];
        Assert.Throws<InvalidDataException>(() => new AntiCheatCatalog([row, row]));
        Assert.Throws<InvalidDataException>(() => new AntiCheatCatalog([row with { Sources = [] }]));
        Assert.True(row.NeedsReview(row.CheckedOn.AddDays(-1)));
        Assert.False(row.NeedsReview(row.CheckedOn.AddMonths(1)));
        Assert.True(row.NeedsReview(row.CheckedOn.AddMonths(1).AddDays(1)));
    }
}
