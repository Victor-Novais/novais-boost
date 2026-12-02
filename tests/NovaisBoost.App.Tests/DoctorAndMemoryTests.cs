using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class DoctorAndMemoryTests
{
    [Theory]
    [InlineData("Microsoft Defender Antivirus")]
    [InlineData("Windows Defender")]
    [InlineData("  MICROSOFT DEFENDER  ")]
    [InlineData("")]
    public void ThirdPartyAntivirusFiltersBuiltInAndEmptyEntries(string excluded) =>
        Assert.Equal(["ESET", "Example AV"], DoctorProbe.ThirdPartyAntivirus([excluded, "example av ", "ESET", "eset", "Example AV"]),
            StringComparer.OrdinalIgnoreCase);

    [Theory]
    [InlineData(1, false, true)]
    [InlineData(0, false, false)]
    [InlineData(0, true, true)]
    public void DoctorMeasuresSuccessfulQueriesAndDistinguishesEmptyResults(int rows, bool allowEmpty, bool responded)
    {
        var (check, results) = DoctorProbe.Measure("TestClass", () => new int[rows], allowEmpty);
        Assert.Equal(rows, results.Length);
        Assert.Equal(responded, check.Responded);
        Assert.True(check.ElapsedMilliseconds >= 0);
        Assert.Equal(responded, check.Error is null);
    }

    [Fact]
    public void DoctorReportsWmiFailureWithoutWritingExceptionTextOutsideJson()
    {
        var (check, results) = DoctorProbe.Measure<string>("Win32_PhysicalMemory", () => throw new TimeoutException("tempo limite [5 s]"), false);
        Assert.Empty(results);
        Assert.False(check.Responded);
        using var json = CommandLineTests.Serialize(check);
        Assert.Equal("tempo limite [5 s]", json.RootElement.GetProperty("error").GetString());
    }

    [Theory]
    [InlineData(0, WindowsHardwareProbe.WmiMemorySource, 1, false)]
    [InlineData(1, WindowsHardwareProbe.WmiMemorySource, 2, false)]
    [InlineData(2, WindowsHardwareProbe.FirmwareMemorySource, 2, true)]
    public void ModuleProbeRetriesAndUsesFirmwareOnlyAfterWmiFails(int failures, string source, int expectedCalls, bool expectedFirmware)
    {
        var module = new MemoryModule("A2", 16L << 30, 6000, 5600, MemoryKind.Ddr5, null, null);
        var calls = new List<TimeSpan>();
        var firmware = false;
        var read = WindowsHardwareProbe.ReadModules(timeout =>
        {
            calls.Add(timeout);
            if (calls.Count <= failures)
                throw new TimeoutException();
            return [module];
        }, () =>
        {
            firmware = true;
            return [module];
        }, new NullLog());
        Assert.Equal(source, read.Source);
        Assert.Equal(module, Assert.Single(read.Modules));
        Assert.Equal(new[] { TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(12) }.Take(expectedCalls), calls);
        Assert.Equal(expectedFirmware, firmware);
    }

    [Fact]
    public void ModuleProbeReturnsUnknownWhenBothSourcesAreEmpty()
    {
        var result = WindowsHardwareProbe.ReadModules(_ => [], () => [], new NullLog());
        Assert.Null(result.Source);
        Assert.Empty(result.Modules);
    }

    [Theory]
    [InlineData(3, false)]
    [InlineData(8, true)]
    [InlineData(9, true)]
    [InlineData(31, true)]
    [InlineData(0, true)]
    [InlineData(2, true)]
    public void ChassisBlocksDesktopSettingsWhenPortableOrUnknown(int chassis, bool blocked) =>
        Assert.Equal(blocked, WindowsHardwareProbe.IsPortableOrUnknown([(ushort)chassis]));
}
