using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class FormFactorProbeTests
{
    [Theory]
    [InlineData(1, PlatformRole.Desktop)]
    [InlineData(2, PlatformRole.Mobile)]
    [InlineData(3, PlatformRole.Workstation)]
    [InlineData(8, PlatformRole.Slate)]
    [InlineData(0, PlatformRole.Unknown)]
    [InlineData(99, PlatformRole.Unknown)]
    public void PlatformRoleMappingHandlesKnownAndFutureValues(int nativeRole, PlatformRole expected) =>
        Assert.Equal(expected, FormFactorProbe.MapPlatformRole(nativeRole));

    [Theory]
    [InlineData(true, 0, PowerSource.Battery)]
    [InlineData(true, 1, PowerSource.Ac)]
    [InlineData(true, 2, PowerSource.Unknown)]
    [InlineData(false, 0, PowerSource.Unknown)]
    public void PowerSourceMappingHandlesUnavailableAndUnknownStatus(bool available, byte acLineStatus, PowerSource expected) =>
        Assert.Equal(expected, FormFactorProbe.MapPowerSource(available, acLineStatus));

    [Fact]
    public void FormFactorClassificationIgnoresPowerFlagsWhenCapabilitiesAreUnavailable()
    {
        var desktop = FormFactorProbe.Classify(PlatformRole.Desktop, false, 1, 1, 0, [], FormFactorPreference.Auto);
        var laptop = FormFactorProbe.Classify(PlatformRole.Unknown, false, 0, 0, 0, [10], FormFactorPreference.Auto);
        var unavailable = FormFactorProbe.Classify(PlatformRole.Unknown, false, 1, 1, 0, [], FormFactorPreference.Auto);

        Assert.Equal(FormFactor.Desktop, desktop.Value);
        Assert.Equal(FormFactor.Laptop, laptop.Value);
        Assert.Equal(FormFactor.Unknown, unavailable.Value);
    }

    [Fact]
    public void ChassisReadFailureFallsBackToUnknownHardwareSignals()
    {
        var log = new RecordingLog();
        var chassis = FormFactorProbe.ReadChassis(() => [3, 10], log);
        var unavailable = FormFactorProbe.ReadChassis(() => throw new InvalidOperationException("fixture failure"), log);

        Assert.Equal(new ushort[] { 3, 10 }, chassis);
        Assert.Empty(unavailable);
        Assert.Equal("Win32_SystemEnclosure.ChassisTypes: fixture failure", Assert.Single(log.Warnings));
    }

    private sealed class RecordingLog : IActionLog
    {
        public List<string> Warnings { get; } = [];
        public void Info(string message) { }
        public void Warning(string message) => Warnings.Add(message);
        public void Error(string message) { }
    }
}
