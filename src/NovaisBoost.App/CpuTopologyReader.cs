using System.Buffers.Binary;
using System.ComponentModel;
using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Reads logical processors, physical cores, and cache relationships without changing system state.</summary>
internal static class CpuTopologyReader
{
    private const int RelationProcessorCore = 0;
    private const int RelationCache = 2;
    private const int MaxNativeBufferBytes = 16 * 1024 * 1024;
    private const int CpuSetRecordBytes = 20;
    private const int RelationHeaderBytes = 8;
    private const int GroupAffinityBytes = 16;

    public static CpuTopology? TryRead()
    {
        if (!OperatingSystem.IsWindows())
            return null;

        try
        {
            var cpuSetData = ReadCpuSetInformation();
            if (cpuSetData is null || !TryParseCpuSets(cpuSetData, out var sets) || sets.Count == 0)
                return null;

            var coreData = ReadProcessorInformationSafely(RelationProcessorCore);
            var cacheData = ReadProcessorInformationSafely(RelationCache);
            var cores = TryParseProcessorCores(coreData, sets, out var parsedCores) ? parsedCores : [];
            var groupCaches = TryParseL3Caches(cacheData, sets, out var parsedCaches) ? parsedCaches : [];
            var legacyCaches = UnambiguousLegacyCaches(groupCaches);
            return new CpuTopology(sets, legacyCaches, groupCaches, cores);
        }
        catch (Exception error) when (error is EntryPointNotFoundException or DllNotFoundException or Win32Exception or SEHException)
        {
            return null;
        }
    }

    internal static bool TryParseCpuSets(ReadOnlySpan<byte> data, out List<CpuSetInfo> sets)
    {
        sets = [];
        for (var offset = 0; offset < data.Length;)
        {
            if (!TryRecordSize(data, offset, out var size) || size < RelationHeaderBytes)
                return false;

            var type = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 4, 4));
            if (type == 0)
            {
                if (size < CpuSetRecordBytes)
                    return false;
                sets.Add(new CpuSetInfo(
                    BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 8, 4)),
                    data[offset + 18],
                    data[offset + 16],
                    BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset + 12, 2)),
                    data[offset + 14],
                    data[offset + 15]));
            }
            offset += size;
        }
        return true;
    }

    internal static bool TryParseProcessorCores(ReadOnlySpan<byte> data, IReadOnlyList<CpuSetInfo> sets, out List<CpuCoreTopology> cores)
    {
        cores = [];
        var nextCoreIndexByGroup = new Dictionary<ushort, int>();
        for (var offset = 0; offset < data.Length;)
        {
            if (!TryRelationRecord(data, offset, RelationProcessorCore, out var size))
                return false;

            const int groupCountOffset = 30;
            const int groupMasksOffset = 32;
            if (size < groupMasksOffset)
                return false;
            var groupCount = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset + groupCountOffset, 2));
            if (groupCount == 0 || (long)groupMasksOffset + (long)GroupAffinityBytes * groupCount > size)
                return false;

            var efficiencyClass = data[offset + 9];
            for (var index = 0; index < groupCount; index++)
            {
                var affinityOffset = offset + groupMasksOffset + index * GroupAffinityBytes;
                var mask = BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(affinityOffset, 8));
                var group = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(affinityOffset + 8, 2));
                if (mask == 0)
                    return false;

                var matchingSet = sets.FirstOrDefault(set => set.Group == group && set.CoreIndex.HasValue &&
                    set.LogicalProcessorIndex < 64 && (mask & (1UL << set.LogicalProcessorIndex)) != 0);
                if (!nextCoreIndexByGroup.TryGetValue(group, out var nextCoreIndex))
                    nextCoreIndex = 0;
                var coreIndex = matchingSet?.CoreIndex ?? (byte)Math.Min(nextCoreIndex, byte.MaxValue);
                cores.Add(new CpuCoreTopology(group, coreIndex, efficiencyClass, mask));
                nextCoreIndexByGroup[group] = Math.Max(nextCoreIndex, coreIndex + 1);
            }
            offset += size;
        }
        return true;
    }

    internal static bool TryParseL3Caches(ReadOnlySpan<byte> data, IReadOnlyList<CpuSetInfo> sets,
        out Dictionary<(ushort Group, byte Llc), long> caches)
    {
        caches = [];
        var conflicts = new HashSet<(ushort Group, byte Llc)>();
        for (var offset = 0; offset < data.Length;)
        {
            if (!TryRelationRecord(data, offset, RelationCache, out var size))
                return false;
            const int groupCountOffset = 38;
            const int groupMasksOffset = 40;
            if (size < groupMasksOffset + GroupAffinityBytes)
                return false;

            var groupCount = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(offset + groupCountOffset, 2));
            if (groupCount == 0 || (long)groupMasksOffset + (long)GroupAffinityBytes * groupCount > size)
                return false;

            if (data[offset + 8] == 3)
            {
                var cacheBytes = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset + 12, 4));
                for (var index = 0; index < groupCount; index++)
                {
                    var affinityOffset = offset + groupMasksOffset + index * GroupAffinityBytes;
                    var mask = BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(affinityOffset, 8));
                    var group = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(affinityOffset + 8, 2));
                    if (mask == 0)
                        return false;
                    var llcIndices = sets.Where(set => set.Group == group && set.LogicalProcessorIndex < 64 &&
                            (mask & (1UL << set.LogicalProcessorIndex)) != 0)
                        .Select(set => set.LastLevelCacheIndex).Distinct().ToArray();
                    if (llcIndices.Length != 1)
                        continue;

                    var key = (group, llcIndices[0]);
                    if (conflicts.Contains(key))
                        continue;
                    if (caches.TryGetValue(key, out var existing) && existing != cacheBytes)
                    {
                        caches.Remove(key);
                        conflicts.Add(key);
                    }
                    else
                        caches[key] = cacheBytes;
                }
            }
            offset += size;
        }
        return true;
    }

    private static Dictionary<byte, long> UnambiguousLegacyCaches(IReadOnlyDictionary<(ushort Group, byte Llc), long> groupCaches) =>
        groupCaches.GroupBy(pair => pair.Key.Llc)
            .Where(group => group.Select(pair => pair.Value).Distinct().Count() == 1)
            .ToDictionary(group => group.Key, group => group.First().Value);

    private static bool TryRelationRecord(ReadOnlySpan<byte> data, int offset, int expectedRelationship, out int size)
    {
        size = 0;
        if (offset < 0 || offset > data.Length - RelationHeaderBytes ||
            BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(offset, 4)) != expectedRelationship)
            return false;
        size = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(offset + 4, 4));
        return size >= RelationHeaderBytes && size <= data.Length - offset;
    }

    private static bool TryRecordSize(ReadOnlySpan<byte> data, int offset, out int size)
    {
        size = 0;
        if (offset < 0 || offset > data.Length - RelationHeaderBytes)
            return false;
        size = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(offset, 4));
        return size >= RelationHeaderBytes && size <= data.Length - offset;
    }

    private static byte[]? ReadCpuSetInformation()
    {
        GetSystemCpuSetInformation(IntPtr.Zero, 0, out var required, IntPtr.Zero, 0);
        if (!IsValidBufferSize(required))
            return null;
        var buffer = Marshal.AllocHGlobal((int)required);
        try
        {
            if (!GetSystemCpuSetInformation(buffer, required, out var returned, IntPtr.Zero, 0) || returned == 0 || returned > required)
                return null;
            var result = new byte[returned];
            Marshal.Copy(buffer, result, 0, result.Length);
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static byte[] ReadProcessorInformation(int relationship)
    {
        GetLogicalProcessorInformationEx(relationship, IntPtr.Zero, out var required);
        if (required == 0 || !IsValidBufferSize(required))
            return [];
        var buffer = Marshal.AllocHGlobal((int)required);
        try
        {
            if (!GetLogicalProcessorInformationEx(relationship, buffer, out var returned) || returned == 0 || returned > required)
                return [];
            var result = new byte[returned];
            Marshal.Copy(buffer, result, 0, result.Length);
            return result;
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    private static byte[] ReadProcessorInformationSafely(int relationship)
    {
        try
        {
            return ReadProcessorInformation(relationship);
        }
        catch (Exception error) when (error is EntryPointNotFoundException or DllNotFoundException or Win32Exception or SEHException)
        {
            return [];
        }
    }

    private static bool IsValidBufferSize(uint length) => length is > 0 and <= MaxNativeBufferBytes;

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetSystemCpuSetInformation(IntPtr information, uint length, out uint returnedLength, IntPtr process, uint flags);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool GetLogicalProcessorInformationEx(int relationship, IntPtr buffer, out uint length);
}
