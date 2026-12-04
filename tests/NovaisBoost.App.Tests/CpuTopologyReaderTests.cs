using System.Buffers.Binary;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class CpuTopologyReaderTests
{
    [Fact]
    public void CpuSetParserMapsGroupCoreCacheAndEfficiencyFields()
    {
        var data = CpuSet(256, group: 1, logical: 3, core: 2, llc: 8, efficiency: 5);

        Assert.True(CpuTopologyReader.TryParseCpuSets(data, out var sets));
        Assert.Equal(new CpuSetInfo(256, 5, 8, 1, 3, 2), Assert.Single(sets));
    }

    [Fact]
    public void CpuSetParserSkipsUnknownRecordsAndRejectsTruncatedRecords()
    {
        var unknown = new byte[8];
        Write32(unknown, 0, 8);
        Write32(unknown, 4, 77);
        Assert.True(CpuTopologyReader.TryParseCpuSets(unknown, out var empty));
        Assert.Empty(empty);

        var truncated = CpuSet(1, 0, 0, 0, 0, 0);
        Assert.False(CpuTopologyReader.TryParseCpuSets(truncated.AsSpan(0, 19), out _));
    }

    [Fact]
    public void ProcessorRelationshipsMapSmtMasksToCoreIndices()
    {
        CpuSetInfo[] sets =
        [
            new(10, 2, 0, 0, 0, 0), new(11, 2, 0, 0, 1, 0),
            new(12, 0, 0, 0, 2, 1), new(13, 0, 0, 0, 3, 1)
        ];
        var data = ProcessorCore(0, 0b0011, 2).Concat(ProcessorCore(0, 0b1100, 0)).ToArray();

        Assert.True(CpuTopologyReader.TryParseProcessorCores(data, sets, out var cores));
        Assert.Collection(cores,
            core => Assert.Equal(new CpuCoreTopology(0, 0, 2, 0b0011), core),
            core => Assert.Equal(new CpuCoreTopology(0, 1, 0, 0b1100), core));
        Assert.False(CpuTopologyReader.TryParseProcessorCores(ProcessorCore(0, 1, 0).AsSpan(0, 47), sets, out _));
    }

    [Fact]
    public void CacheRelationshipsMatchAffinityInsteadOfEnumerationOrder()
    {
        CpuSetInfo[] sets =
        [
            new(20, 0, 0, 0, 0), new(21, 0, 0, 0, 1),
            new(22, 0, 7, 0, 2), new(23, 0, 7, 0, 3)
        ];
        var data = Cache(group: 0, mask: 0b1100, bytes: 96 * 1024 * 1024)
            .Concat(Cache(group: 0, mask: 0b0011, bytes: 32 * 1024 * 1024)).ToArray();

        Assert.True(CpuTopologyReader.TryParseL3Caches(data, sets, out var caches));
        Assert.Equal(32 * 1024 * 1024, caches[(0, 0)]);
        Assert.Equal(96 * 1024 * 1024, caches[(0, 7)]);
        var topology = new CpuTopology(sets, new Dictionary<byte, long>(), caches);
        Assert.Equal(new uint[] { 20, 21 }, topology.BackgroundSets());
        Assert.Equal(new uint[] { 22, 23 }, topology.GameSets());
    }

    [Fact]
    public void CacheRelationshipsDoNotGuessWhenAffinitySpansDifferentLlcIndices()
    {
        CpuSetInfo[] sets = [new(1, 0, 0, 0, 0), new(2, 0, 1, 0, 1)];
        var data = Cache(group: 0, mask: 0b11, bytes: 64 * 1024 * 1024);

        Assert.True(CpuTopologyReader.TryParseL3Caches(data, sets, out var caches));
        Assert.Empty(caches);
    }

    [Fact]
    public void CacheRelationshipsKeepSameLlcIndexSeparateAcrossGroups()
    {
        CpuSetInfo[] sets =
        [
            new(10, 0, 0, 0, 0), new(11, 0, 7, 0, 1),
            new(12, 0, 0, 1, 0), new(13, 0, 7, 1, 1)
        ];
        var data = Cache(0, 0b01, 32 * 1024 * 1024)
            .Concat(Cache(0, 0b10, 96 * 1024 * 1024))
            .Concat(Cache(1, 0b01, 16 * 1024 * 1024))
            .Concat(Cache(1, 0b10, 64 * 1024 * 1024)).ToArray();

        Assert.True(CpuTopologyReader.TryParseL3Caches(data, sets, out var caches));
        Assert.Equal(32 * 1024 * 1024, caches[(0, 0)]);
        Assert.Equal(96 * 1024 * 1024, caches[(0, 7)]);
        Assert.Equal(16 * 1024 * 1024, caches[(1, 0)]);
        Assert.Equal(64 * 1024 * 1024, caches[(1, 7)]);
    }

    [Fact]
    public void CacheParserRejectsTruncatedVariableLengthRelationship()
    {
        var record = Cache(group: 0, mask: 1, bytes: 32 * 1024 * 1024);

        Assert.False(CpuTopologyReader.TryParseL3Caches(record.AsSpan(0, 55), [new CpuSetInfo(1, 0, 0, 0, 0)], out _));
    }

    private static byte[] CpuSet(uint id, ushort group, byte logical, byte core, byte llc, byte efficiency)
    {
        var record = new byte[20];
        Write32(record, 0, 20);
        Write32(record, 4, 0);
        Write32(record, 8, id);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(12, 2), group);
        record[14] = logical;
        record[15] = core;
        record[16] = llc;
        record[18] = efficiency;
        return record;
    }

    private static byte[] ProcessorCore(ushort group, ulong mask, byte efficiency)
    {
        var record = new byte[48];
        Write32(record, 0, 0);
        Write32(record, 4, 48);
        record[9] = efficiency;
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(30, 2), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(32, 8), mask);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(40, 2), group);
        return record;
    }

    private static byte[] Cache(ushort group, ulong mask, uint bytes)
    {
        var record = new byte[56];
        Write32(record, 0, 2);
        Write32(record, 4, 56);
        record[8] = 3;
        Write32(record, 12, bytes);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(38, 2), 1);
        BinaryPrimitives.WriteUInt64LittleEndian(record.AsSpan(40, 8), mask);
        BinaryPrimitives.WriteUInt16LittleEndian(record.AsSpan(48, 2), group);
        return record;
    }

    private static void Write32(byte[] data, int offset, uint value) =>
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(offset, 4), value);
}
