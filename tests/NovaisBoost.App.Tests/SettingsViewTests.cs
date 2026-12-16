using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class SettingsViewTests
{
    [Theory]
    [InlineData("settings.touchProtected")]
    [InlineData("settings.efficiency")]
    [InlineData("settings.backgroundCpuSets")]
    [InlineData("settings.gameCpuSets")]
    [InlineData("settings.obsCpuSets")]
    [InlineData("settings.powerPlan")]
    [InlineData("settings.standby")]
    [InlineData("settings.wifi")]
    [InlineData("settings.browsers")]
    [InlineData("settings.launchers")]
    [InlineData("settings.updates")]
    [InlineData("settings.beta")]
    [InlineData("settings.errors")]
    public void BooleanOptionsRoundTripAndKeepTheOtherLabelsAndValues(string key)
    {
        var initial = key == "settings.beta"
            ? new AppSettings(Beta: new BetaSettings(Prompted: true, Endpoint: "https://example.invalid/receiver", Code: "fake-beta-code"))
            : new AppSettings();
        var options = SettingsView.Options(initial, () => throw new InvalidOperationException("Unexpected PSU prompt."));
        var index = Array.FindIndex(options, option => option.Label == Strings.T(key));
        Assert.True(index >= 0);
        var updated = options[index].Toggle(initial);
        var toggled = SettingsView.Options(updated, () => throw new InvalidOperationException("Unexpected PSU prompt."));
        Assert.NotEqual(options[index].Value, toggled[index].Value);
        Assert.Equal(options.Where((_, position) => position != index).Select(item => (item.Label, item.Value)),
            toggled.Where((_, position) => position != index).Select(item => (item.Label, item.Value)));
        Assert.Equal(options[index].Value, SettingsView.Options(toggled[index].Toggle(updated), () => new PcSettings())[index].Value);
    }

    [Fact]
    public void FormFactorOptionCyclesAndKeepsThePowerSupplySettings()
    {
        var settings = new AppSettings(Pc: new PcSettings(750, PsuRating.Gold));
        foreach (var expected in new[] { FormFactorPreference.Desktop, FormFactorPreference.Laptop, FormFactorPreference.Auto })
        {
            var option = Assert.Single(SettingsView.Options(settings, () => new PcSettings()), option => option.Label == Strings.T("formFactor.label"));
            settings = option.Toggle(settings);
            Assert.Equal(new PcSettings(750, PsuRating.Gold, expected), settings.Pc);
        }
    }

    [Theory]
    [InlineData(null, "auto", Strings.Portuguese)]
    [InlineData("auto", "auto", Strings.Portuguese)]
    [InlineData(Strings.Portuguese, Strings.Portuguese, Strings.English)]
    [InlineData(Strings.English, Strings.English, "auto")]
    public void SettingsLanguageCyclesAndDisplaysItsCurrentValue(string? language, string label, string next)
    {
        var settings = new AppSettings(Language: language);
        var option = SettingsView.Options(settings, () => new PcSettings())[^1];
        Assert.Equal(label, option.Value);
        Assert.Equal(next, option.Toggle(settings).Language);
    }

    [Theory]
    [InlineData(PriorityLevel.AboveNormal, "settings.aboveNormal", PriorityLevel.High)]
    [InlineData(PriorityLevel.High, "settings.high", PriorityLevel.AboveNormal)]
    public void SettingsPriorityTogglesWithoutChangingOtherOptions(PriorityLevel current, string label, PriorityLevel next)
    {
        var settings = new AppSettings(new GuardianSettings(GamePriority: current, ObsCpuSets: true), Cleanup: new CleanupSettings(Browsers: true));
        var option = SettingsView.Options(settings, () => new PcSettings())[0];
        Assert.Equal(Strings.T(label), option.Value);
        var updated = option.Toggle(settings);
        Assert.Equal(next, updated.GuardianOrDefault.GamePriority);
        Assert.True(updated.GuardianOrDefault.ObsCpuSets);
        Assert.Equal(settings.Cleanup, updated.Cleanup);
    }

    [Fact]
    public void PowerSupplyOptionReadsThePromptOnlyWhenSelected()
    {
        var settings = new AppSettings(Pc: new PcSettings(750, PsuRating.Gold));
        var prompts = 0;
        var option = SettingsView.Options(settings, () =>
        {
            prompts++;
            return new PcSettings(850, PsuRating.Platinum);
        })[^2];
        Assert.Equal(0, prompts);
        Assert.Contains("750 W", option.Value);
        Assert.Equal(new PcSettings(850, PsuRating.Platinum), option.Toggle(settings).Pc);
        Assert.Equal(1, prompts);
    }

    [Fact]
    public void CommunityToggleBindsConsentToTheBetaServer()
    {
        const string server = "https://beta.example.org";
        var original = new CommunitySettings(Endpoint: "https://old.example.org");
        var settings = new AppSettings(Community: original,
            Beta: new BetaSettings(Endpoint: server, Code: "fake-beta-code"));
        var option = Assert.Single(SettingsView.Options(settings, () => new PcSettings()), item => item.Label == Strings.T("settings.community"));
        var changed = option.Toggle(settings).CommunityOrDefault;
        Assert.True(changed.Prompted);
        Assert.True(changed.Enabled);
        Assert.Equal(server, changed.Endpoint);
    }

    [Fact]
    public void BetaConsentCannotBeEnabledWithoutAnInvitationAndIsBoundToTheShownReceiver()
    {
        var empty = new AppSettings();
        var missingInviteOption = Assert.Single(SettingsView.Options(empty, () => new PcSettings()), option => option.Label == Strings.T("settings.beta"));
        Assert.Equal(Strings.T("beta.inviteMissing"), missingInviteOption.Value);
        Assert.Throws<InvalidDataException>(() => missingInviteOption.Toggle(empty));

        const string endpoint = "https://example.invalid/receiver";
        var invited = new AppSettings(Beta: new BetaSettings(Prompted: true, Endpoint: endpoint, Code: "fake-beta-code"));
        var option = Assert.Single(SettingsView.Options(invited, () => new PcSettings()), item => item.Label == Strings.T("settings.beta"));
        var enabled = option.Toggle(invited).BetaOrDefault;
        Assert.True(BetaConsentGate.IsAllowed(invited with { Beta = enabled }));
        Assert.Equal(endpoint, enabled.ConsentEndpoint);
        var disabled = option.Toggle(invited with { Beta = enabled }).BetaOrDefault;
        Assert.False(disabled.Enabled);
        Assert.Null(disabled.ConsentEndpoint);
    }

    [Fact]
    public void PcNameSettingRenamesTheChosenLabelWithoutChangingTheInstallationId()
    {
        var installationId = Guid.NewGuid().ToString("D");
        var settings = new AppSettings(Beta: new BetaSettings(PcName: "Meu PC", InstallationId: installationId));
        string? currentName = null;
        var option = Assert.Single(SettingsView.Options(settings, () => new PcSettings(), current =>
        {
            currentName = current;
            return "Meu PC-2";
        }), item => item.Label == Strings.T("settings.pcName"));

        var renamed = option.Toggle(settings).BetaOrDefault;

        Assert.Equal("Meu PC", currentName);
        Assert.Equal("Meu PC-2", renamed.PcName);
        Assert.Equal(installationId, renamed.InstallationId);
        Assert.Throws<InvalidDataException>(() => SettingsView.Options(settings, () => new PcSettings(), _ => "bad_name")
            .Single(item => item.Label == Strings.T("settings.pcName")).Toggle(settings));
    }
}
