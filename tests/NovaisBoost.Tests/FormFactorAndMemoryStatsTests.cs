using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class FormFactorAndMemoryStatsTests
{
    [Theory]
    [InlineData(3, PlatformRole.Unknown, false, false, false, FormFactor.Desktop, "Win32_SystemEnclosure.ChassisTypes")]
    [InlineData(1, PlatformRole.Desktop, false, false, false, FormFactor.Desktop, "PowerDeterminePlatformRoleEx")]
    [InlineData(3, PlatformRole.Desktop, false, true, true, FormFactor.Desktop, "PowerDeterminePlatformRoleEx")]
    [InlineData(3, PlatformRole.Desktop, true, false, false, FormFactor.Laptop, "SystemPowerCapabilities.LidPresent")]
    [InlineData(3, PlatformRole.Desktop, false, true, false, FormFactor.Laptop, "SystemPowerCapabilities.SystemBatteriesPresent")]
    [InlineData(31, PlatformRole.Workstation, false, false, false, FormFactor.Laptop, "Win32_SystemEnclosure.ChassisTypes")]
    [InlineData(0, PlatformRole.Slate, false, false, false, FormFactor.Laptop, "PowerDeterminePlatformRoleEx")]
    [InlineData(3, PlatformRole.Mobile, false, false, false, FormFactor.Laptop, "PowerDeterminePlatformRoleEx")]
    [InlineData(2, PlatformRole.Unknown, false, false, false, FormFactor.Unknown, "PowerDeterminePlatformRoleEx / SystemPowerCapabilities / ChassisTypes")]
    public void PortableSignalsTakePrecedenceOverDesktopSignals(int chassis, PlatformRole role, bool lid, bool battery, bool ups,
        FormFactor expected, string source)
    {
        var form = FormFactorClassifier.Classify(new(role, lid, battery, ups, [(ushort)chassis]));
        Assert.Equal(expected, form.Value);
        Assert.Equal(source, form.Source);
    }

    [Theory]
    [InlineData(FormFactor.Unknown, FormFactorPreference.Desktop, FormFactor.Desktop, false)]
    [InlineData(FormFactor.Unknown, FormFactorPreference.Laptop, FormFactor.Laptop, false)]
    [InlineData(FormFactor.Laptop, FormFactorPreference.Desktop, FormFactor.Laptop, true)]
    [InlineData(FormFactor.Desktop, FormFactorPreference.Laptop, FormFactor.Desktop, false)]
    public void OverrideIsEffectiveOnlyOnUnknownHardware(FormFactor detected, FormFactorPreference preference, FormFactor expected, bool ignored)
    {
        var form = FormFactorClassifier.Classify(new(PlatformRole.Unknown, detected == FormFactor.Laptop, false, false,
            detected == FormFactor.Desktop ? [(ushort)3] : []), preference);
        Assert.Equal(expected, form.Value);
        Assert.Equal(ignored, form.DesktopOverrideIgnored);
        if (detected == FormFactor.Unknown)
            Assert.Equal("settings.json: pc.formFactor", form.Source);
    }

    [Fact]
    public void UnknownFormFactorBlocksDesktopTweaksWithItsOwnReason()
    {
        var desktop = DiagnosticsTests.HealthyPc();
        var pc = desktop with { Os = desktop.Os with { FormFactor = FormFactor.Unknown } };
        Assert.False(pc.Os.IsLaptop);
        Assert.Equal(Strings.T("formFactor.desktopBlocked"), Compatibility.Check(new(["desktop"], []), pc));
    }

    [Theory]
    [InlineData("auto", FormFactorPreference.Auto)]
    [InlineData("desktop", FormFactorPreference.Desktop)]
    [InlineData("laptop", FormFactorPreference.Laptop)]
    public void SettingsParseAndPreserveFormFactor(string raw, FormFactorPreference expected)
    {
        var settings = AppSettings.Parse($$$"""{"pc":{"formFactor":"{{{raw}}}"}}""");
        Assert.Equal(expected, settings.PcOrDefault.FormFactor);
        Assert.Equal(expected, AppSettings.Parse(settings.Serialize()).PcOrDefault.FormFactor);
    }

    [Fact]
    public void InvalidSettingsRejectUnknownFormFactor() =>
        Assert.Throws<InvalidDataException>(() => AppSettings.Parse("""{"pc":{"formFactor":"server"}}"""));

    [Fact]
    public void MemoryListsConvertAllPrioritiesAndHandleZeroPages()
    {
        Assert.Equal(new MemoryStats(20_480, 147_456), MemoryStats.From(2, 3, [1, 2, 3, 4, 5, 6, 7, 8], 4096));
        Assert.Equal(default, MemoryStats.From(0, 0, new ulong[8], 4096));
    }

    [Fact]
    public void MemoryListsRejectOverflowBetweenPageCountsAndWithinByteConversions()
    {
        Assert.Throws<OverflowException>(() => MemoryStats.From(ulong.MaxValue, 1, [], 4096));
        Assert.Throws<OverflowException>(() => MemoryStats.From(0, 0, [ulong.MaxValue, 1], 4096));
        Assert.Throws<OverflowException>(() => MemoryStats.From(ulong.MaxValue / 4096, 0, [], 4096));
        Assert.Throws<ArgumentOutOfRangeException>(() => MemoryStats.From(0, 0, [], 0));
    }
}
