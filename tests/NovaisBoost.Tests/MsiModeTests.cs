using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class MsiModeTests
{
    [Theory]
    [InlineData("Display", null, "msi-mode")]
    [InlineData("Display", 0, null)]
    [InlineData("Display", 1, null)]
    [InlineData("SCSIAdapter", null, "msi-mode")]
    [InlineData("SCSIAdapter", 0, null)]
    [InlineData("SCSIAdapter", 1, null)]
    [InlineData("Net", null, "msi-mode")]
    [InlineData("Net", 0, null)]
    [InlineData("Net", 1, null)]
    [InlineData("USB", null, "msi-mode-other")]
    [InlineData("USB", 0, null)]
    [InlineData("USB", 1, null)]
    [InlineData("HDC", null, "msi-mode-other")]
    [InlineData("HDC", 0, null)]
    [InlineData("HDC", 1, null)]
    public void EligibilityDependsOnTheDeviceClassAndAbsentDriverValue(string deviceClass, int? driverValue, string? expected) =>
        Assert.Equal(expected, MsiModeRules.TweakFor(true, driverValue, deviceClass, [@"PCI\CC_010802"]));

    [Fact]
    public void UnknownDeviceNonNvmeStorageOrMissingRegistryKeyNeverQualify()
    {
        Assert.Null(MsiModeRules.TweakFor(true, null, "SCSIAdapter", [@"PCI\CC_010601"]));
        Assert.Null(MsiModeRules.TweakFor(true, null, "MEDIA", []));
        Assert.Null(MsiModeRules.TweakFor(false, null, "Display", []));
        Assert.Null(MsiModeRules.TweakFor(true, "0", "Net", []));
        Assert.Equal("msi-mode", MsiModeRules.TweakFor(true, null, "scsiadapter", [@"PCI\VEN_1234&DEV_5678&CC_010802"]));
    }

    [Fact]
    public void UsbAndHdcTemplateIsExperimentalAndUsesTheSameWriteGuard()
    {
        var templates = TweakCatalog.LoadDynamicTemplates();
        Assert.Equal("msi-mode", Assert.Single(TweakLevels.Select(templates, TweakLevel.Extreme)).Id);
        Assert.Equal(TweakEvidence.Experimental, templates.Single(tweak => tweak.Id == "msi-mode-other").Evidence);
        Assert.All(templates, tweak => Assert.True(Assert.IsType<RegistryAction>(Assert.Single(tweak.Actions)).OnlyIfValueMissing));
    }
}

public sealed partial class TweakEngineTests
{
    private static RegistryAction MsiAction() => Assert.IsType<RegistryAction>(
        TweakCatalog.LoadDynamicTemplates().Single(tweak => tweak.Id == "msi-mode").Actions.Single());

    [Fact]
    public void MsiWriteOnlyUsesAnExistingKeyAndRevertsToAnAbsentValue()
    {
        var action = MsiAction();
        var tweak = Tweak("fake-msi", action);
        Assert.Empty(Engine.Detect(tweak));
        _windows.Seed(action with { ValueName = "ExistingDriverValue" }, RegistryValue.From(RegistryValueType.Dword, 7));
        Assert.Single(Engine.Apply(tweak, dryRun: false));
        Assert.Equal(1, _windows.Read(action).Value?.Value.GetInt32());
        Assert.Single(Engine.Revert(tweak.Id, dryRun: false));
        Assert.Equal(new RegistryState(true, null), _windows.Read(action));
    }

    [Fact]
    public void MsiWritePreservesDriverZeroFromBeforeAndAfterApply()
    {
        var action = MsiAction();
        var tweak = Tweak("fake-msi", action);
        var driverZero = RegistryValue.From(RegistryValueType.Dword, 0);
        _windows.Seed(action with { ValueName = "ExistingDriverValue" }, RegistryValue.From(RegistryValueType.Dword, 7));
        var preview = Engine.Detect(tweak);
        _windows.Seed(action, driverZero);
        Assert.Throws<InvalidOperationException>(() => Engine.Apply(tweak, dryRun: false, reviewedChanges: preview));
        Assert.Empty(Engine.Apply(tweak, dryRun: false));
        Assert.Equal(0, _windows.Read(action).Value?.Value.GetInt32());

        _windows.Write(action, new RegistryState(true, null));
        Assert.Single(Engine.Apply(tweak, dryRun: false));
        _windows.Seed(action, driverZero);
        Assert.Empty(Engine.Revert(tweak.Id, dryRun: false));
        Assert.Equal(0, _windows.Read(action).Value?.Value.GetInt32());
        Assert.Null(Snapshots.GetActive());
    }

    [Fact]
    public void RevertingAnOlderMsiBackupPreservesAZeroTheDriverSetLater()
    {
        var legacy = MsiAction() with { OnlyIfValueMissing = false };
        var tweak = Tweak("msi-mode", legacy);
        Assert.Single(Engine.Apply(tweak, dryRun: false));
        _windows.Seed(legacy, RegistryValue.From(RegistryValueType.Dword, 0));
        Assert.Empty(Engine.RevertAll(dryRun: false));
        Assert.Equal(0, _windows.Read(legacy).Value?.Value.GetInt32());
    }
}
