using System.Text.Json;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class DoctorAndMemoryTests
{
    [Fact]
    public void IntegratedGpuHasNoPcieLink()
    {
        const string name = "AMD Radeon(TM) Graphics";
        var id = new GpuPciId(0x1002, 0x15BF);
        Assert.Null(WindowsHardwareProbe.ReadGpuPcie(id, () => throw new InvalidOperationException("Unexpected PCIe read")));
        var gpu = new GpuInfo(name, null, null, null, null, new PcieLink(4, 16, 1, 4), PciId: id);
        using var json = CommandLineTests.Serialize(gpu);
        Assert.False(json.RootElement.TryGetProperty("pcie", out _));
    }

    [Fact]
    public void PcieReaderRunsOnlyForKnownDiscreteAdapters()
    {
        var expected = new PcieLink(8, 16, 4, 4);
        Assert.Equal(expected, WindowsHardwareProbe.ReadGpuPcie(new(0x10DE, 0x2786), () => expected));
        Assert.Null(WindowsHardwareProbe.ReadGpuPcie(new(0x10DE, 0xFFFF),
            () => throw new InvalidOperationException("Unexpected PCIe read")));
    }

    [Fact]
    public void DoctorDoesNotWaitForUnusedCounters()
    {
        var queries = DoctorProbe.CollectWmi((name, query, _, _, _) =>
        {
            Assert.DoesNotContain("PerfFormattedData", query, StringComparison.OrdinalIgnoreCase);
            return (new DoctorWmi(name, 0, true), []);
        });
        Assert.Contains(queries, query => query.Check.Name == "Win32_PhysicalMemory");
        Assert.Contains(queries, query => query.Check.Name == "Win32_Processor");
        Assert.Contains(queries, query => query.Check.Name == "AntivirusProduct");
    }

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
    [InlineData("usable", WindowsHardwareProbe.FirmwareMemorySource, 0)]
    [InlineData("empty", WindowsHardwareProbe.WmiMemorySource, 1)]
    [InlineData("truncated", WindowsHardwareProbe.WmiMemorySource, 1)]
    [InlineData("throws", WindowsHardwareProbe.WmiMemorySource, 1)]
    public void ModuleProbeUsesFirmwareBeforeOneBoundedWmiFallback(string firmware, string source, int expectedCalls)
    {
        var module = new MemoryModule("A2", 16L << 30, 6000, 5600, MemoryKind.Ddr5, null, null);
        var calls = new List<TimeSpan>();
        var read = WindowsHardwareProbe.ReadModules(timeout =>
        {
            calls.Add(timeout);
            return [module];
        }, () => firmware switch
        {
            "usable" => [module],
            "truncated" => SmbiosMemory.Parse([0, 3, 6, 0, 30, 0, 0, 0, 17, 4, 0]),
            "throws" => throw new InvalidOperationException(),
            _ => []
        }, new NullLog());
        Assert.Equal(source, read.Source);
        Assert.Equal(module, Assert.Single(read.Modules));
        Assert.Equal(expectedCalls, calls.Count);
        Assert.All(calls, timeout => Assert.InRange(timeout, TimeSpan.FromMilliseconds(1), TimeSpan.FromSeconds(5)));
    }

    [Fact]
    public void ModuleProbeReturnsUnknownWhenBothSourcesAreEmpty()
    {
        var result = WindowsHardwareProbe.ReadModules(_ => [], () => [], new NullLog());
        Assert.Null(result.Source);
        Assert.Empty(result.Modules);
    }

    [Fact]
    public void WmiTimeoutKeepsPartialFirmwareData()
    {
        var module = new MemoryModule("A2", 16L << 30, 0, 0, MemoryKind.Ddr5, null, null);
        var result = WindowsHardwareProbe.ReadModules(_ => throw new TimeoutException(), () => [module], new NullLog());
        Assert.Equal(WindowsHardwareProbe.FirmwareMemorySource, result.Source);
        Assert.Equal(module, Assert.Single(result.Modules));
    }

    [Fact]
    public void PartialReadPrefersTheSourceWithMoreIdentifiableSlots()
    {
        var module = new MemoryModule("?", 16L << 30, 0, 0, MemoryKind.Ddr5, null, null);
        var result = WindowsHardwareProbe.ReadModules(_ => [module with { Bank = "CHANNEL A" }], () => [module], new NullLog());
        Assert.Equal(WindowsHardwareProbe.WmiMemorySource, result.Source);
        Assert.Equal("CHANNEL A", Assert.Single(result.Modules).Bank);
    }

    [Fact]
    public void DiagnosticOsJsonKeepsUnknownDistinctFromDesktop()
    {
        var os = new OsInfo("Windows", "26200", null, TimeSpan.Zero, FormFactor.Unknown, false, "test");
        using var json = CommandLineTests.Serialize(os);
        Assert.Equal("unknown", json.RootElement.GetProperty("formFactor").GetString());
        Assert.False(json.RootElement.GetProperty("isLaptop").GetBoolean());
        Assert.Equal(os, json.RootElement.Deserialize<OsInfo>(ReportStore.Json));
    }
}
