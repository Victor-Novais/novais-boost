using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record MemoryUsage(long Total, long Available, long NonPaged)
{
    public long? CommitTotal { get; init; }
    public long? CommitLimit { get; init; }

    public double? UsedPercent => Total > 0 ? 100d * (Total - Available) / Total : null;
}

internal static class NativeMemory
{
    private const int SystemMemoryListInformation = 80;
    internal const string ProfilePrivilege = "SeProfileSingleProcessPrivilege";
    private static readonly Lazy<bool> ProfilePrivilegeEnabled = new(() => Privileges.Enable(ProfilePrivilege));

    public static MemoryUsage ReadUsage()
    {
        if (!K32GetPerformanceInfo(out var data, (uint)Marshal.SizeOf<PerformanceInformation>()))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        long Bytes(nuint pages) => checked((long)((ulong)pages * data.PageSize));
        return new MemoryUsage(Bytes(data.PhysicalTotal), Bytes(data.PhysicalAvailable), Bytes(data.KernelNonPaged))
        {
            CommitTotal = Bytes(data.CommitTotal), CommitLimit = Bytes(data.CommitLimit)
        };
    }

    public static MemoryStats ReadLists()
    {
        // The privilege must already be in the token. Current Windows also allows this query without it.
        _ = ProfilePrivilegeEnabled.Value;
        var status = NtQuerySystemInformation(SystemMemoryListInformation, out var lists, (uint)Marshal.SizeOf<MemoryLists>(), out _);
        if (status != 0)
            throw new InvalidOperationException(Strings.T("memory.listsError", $"0x{status:X8}"));
        Span<ulong> standby = stackalloc ulong[8];
        for (var index = 0; index < standby.Length; index++)
            standby[index] = lists.PageCountByPriority[index];
        return MemoryStats.From(lists.ZeroPageCount, lists.FreePageCount, standby, (ulong)Environment.SystemPageSize);
    }

    // https://learn.microsoft.com/windows/win32/api/psapi/ns-psapi-performance_information
    [StructLayout(LayoutKind.Sequential)]
    private struct PerformanceInformation
    {
        public uint Size;
        public nuint CommitTotal, CommitLimit, CommitPeak, PhysicalTotal, PhysicalAvailable, SystemCache,
            KernelTotal, KernelPaged, KernelNonPaged, PageSize;
        public uint HandleCount, ProcessCount, ThreadCount;
    }

    // phnt SYSTEM_MEMORY_LIST_INFORMATION: https://github.com/winsiderss/systeminformer/blob/master/phnt/include/ntexapi.h
    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryLists
    {
        public nuint ZeroPageCount, FreePageCount, ModifiedPageCount, ModifiedNoWritePageCount, BadPageCount;
        public PageCounts PageCountByPriority, RepurposedPagesByPriority;
        public nuint ModifiedPageCountPageFile;
    }

    [InlineArray(8)]
    private struct PageCounts { private nuint _first; }

    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool K32GetPerformanceInfo(out PerformanceInformation information, uint size);

    [DllImport("ntdll.dll", ExactSpelling = true)]
    private static extern int NtQuerySystemInformation(int informationClass, out MemoryLists information, uint size, out uint returned);
}
