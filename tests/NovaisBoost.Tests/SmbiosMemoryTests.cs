using System.Buffers.Binary;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class SmbiosMemoryTests
{
    [Fact]
    public void Type17DecodesTheModuleAndIgnoresEmptySlots()
    {
        var dimm = new byte[0x22];
        dimm[0] = 17;
        dimm[1] = (byte)dimm.Length;
        dimm[0x10] = 1;
        dimm[0x11] = 2;
        dimm[0x12] = 34;
        dimm[0x17] = 3;
        dimm[0x1A] = 4;
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x0C), 16 * 1024);
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x15), 6000);
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x20), 5200);
        byte[] empty = [17, 0x15, 0, 0, .. new byte[19]];
        var bytes = Raw([.. empty, .. dimm, .. "DIMM_A2\0BANK 1\0Kingston\0KF560C30-16 \0\0"u8, 127, 4, 0, 0, 0, 0]);
        var module = Assert.Single(SmbiosMemory.Parse(bytes));
        Assert.Equal(new MemoryModule("DIMM_A2", 16L << 30, 6000, 5200, MemoryKind.Ddr5, "Kingston", "KF560C30-16", "BANK 1"), module);
    }

    [Fact]
    public void Type17ReadsExtendedSizeAndSpeedFields()
    {
        var dimm = new byte[0x5C];
        dimm[0] = 17;
        dimm[1] = (byte)dimm.Length;
        dimm[0x12] = 26;
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x0C), 0x7FFF);
        BinaryPrimitives.WriteUInt32LittleEndian(dimm.AsSpan(0x1C), 64 * 1024);
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x15), 0xFFFF);
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x20), 0xFFFF);
        BinaryPrimitives.WriteUInt32LittleEndian(dimm.AsSpan(0x54), 80000);
        BinaryPrimitives.WriteUInt32LittleEndian(dimm.AsSpan(0x58), 74000);
        var module = Assert.Single(SmbiosMemory.Parse(Raw([.. dimm, 0, 0])));
        Assert.Equal(new MemoryModule("?", 64L << 30, 80000, 74000, MemoryKind.Ddr4, null, null), module);
    }

    [Fact]
    public void SmbiosDeviceAndBankLocatorsFeedTheMemoryChannelRule()
    {
        var dimm = new byte[0x22];
        dimm[0] = 17;
        dimm[1] = (byte)dimm.Length;
        dimm[0x10] = 1;
        dimm[0x11] = 2;
        dimm[0x12] = 34;
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x0C), 16 * 1024);
        BinaryPrimitives.WriteUInt16LittleEndian(dimm.AsSpan(0x20), 5200);
        var modules = SmbiosMemory.Parse(Raw([.. dimm, .. "DIMM_A1\0BANK 0\0\0"u8,
            .. dimm, .. "DIMM 2\0P0 CHANNEL A\0\0"u8]));
        var pc = DiagnosticsTests.HealthyPc();
        var report = Diagnostics.Evaluate(pc with { Memory = pc.Memory! with { Modules = modules, ModuleSource = "SMBIOS tipo 17" } }, DiagnosticsTests.Today);
        var finding = Assert.Single(report.Findings, finding => finding.Id == "ram-same-channel");
        Assert.Contains("SMBIOS tipo 17", finding.Source);
    }

    [Fact]
    public void TruncatedTablesCannotInventMemoryModules()
    {
        Assert.Empty(SmbiosMemory.Parse([0, 3, 6, 0]));
        Assert.Empty(SmbiosMemory.Parse(Raw([17, 0x22, 0, 0])));
        Assert.Empty(SmbiosMemory.Parse(Raw([17, 0x15, 0, 0, .. new byte[17], (byte)'X', 0])));
    }

    [Fact]
    public void MissingModuleInformationProducesAWarningEvenWhenUsageIsKnown()
    {
        var pc = DiagnosticsTests.HealthyPc();
        foreach (var memory in new MemoryInfo?[] { null, pc.Memory! with { Modules = [] },
                     pc.Memory! with { Modules = [pc.Memory.Modules[0] with { ConfiguredMts = 0 }] } })
        {
            var report = Diagnostics.Evaluate(pc with { Memory = memory }, DiagnosticsTests.Today);
            var finding = Assert.Single(report.Findings, finding => finding.Id == "memory-unreadable");
            Assert.Equal(Severity.Warning, finding.Severity);
            Assert.Equal(FindingCategory.Memory, finding.Category);
        }
    }

    private static byte[] Raw(byte[] table)
    {
        byte[] raw = [0, 3, 6, 0, 0, 0, 0, 0, .. table];
        BinaryPrimitives.WriteUInt32LittleEndian(raw.AsSpan(4), (uint)table.Length);
        return raw;
    }
}
