using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class PcNamePolicyTests
{
    [Theory]
    [InlineData("Meu PC")]
    [InlineData("PC Sala-2")]
    [InlineData("Máquina do João")]
    [InlineData("台式机 1")]
    public void AcceptsLettersNumbersSpacesAndHyphens(string value) => Assert.True(PcNamePolicy.IsValid(value));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("PC_name")]
    [InlineData("PC.name")]
    [InlineData("PC/name")]
    [InlineData("abcdefghijklmnopqrstuvwxyz123456789012345")]
    public void RejectsEmptyShortLongOrDisallowedNames(string? value) => Assert.False(PcNamePolicy.IsValid(value));

    [Fact]
    public void NormalizeTrimsOnlyTheOuterWhitespace()
    {
        Assert.Equal("Meu PC", PcNamePolicy.Normalize("  Meu PC  "));
        Assert.True(PcNamePolicy.IsValid(PcNamePolicy.Normalize("  Meu PC  ")));
    }

    [Fact]
    public void SettingsRoundTripTheChosenNameAndRejectInvalidStoredNames()
    {
        var settings = AppSettings.Default with { Beta = new BetaSettings(PcNamePolicy.SuggestedName) };
        Assert.Equal(PcNamePolicy.SuggestedName, AppSettings.Parse(settings.Serialize()).BetaOrDefault.PcName);

        var invalid = settings with { Beta = new BetaSettings("bad_name") };
        Assert.Throws<InvalidDataException>(() => AppSettings.Parse(invalid.Serialize()));
    }

    [Fact]
    public void PromptTextsExistInBothSupportedLanguages()
    {
        foreach (var language in Strings.Languages)
            foreach (var key in new[] { "beta.pcNameTitle", "beta.pcNamePrompt", "beta.pcNameSuggested", "beta.pcNameInvalid", "beta.pcNameSave",
                         "beta.pcNameSaved", "beta.installationIdInvalid", "beta.installationIdCreated", "settings.pcName", "settings.betaDelete",
                         "beta.deletionAvailable", "beta.deletionUnavailable", "beta.deletion.confirm", "beta.deletionConfirmed", "beta.deletion.send",
                         "beta.deletion.decline", "beta.deletionSent",
                         "beta.deletionRequested", "beta.deletionFailed" })
                Assert.NotEqual(key, Strings.In(language, key));
    }
}
