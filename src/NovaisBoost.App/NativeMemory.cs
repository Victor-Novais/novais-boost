using System.ComponentModel;
using System.Runtime.InteropServices;

namespace NovaisBoost.App;

internal sealed record MemoryUsage(long Total, long Available, long NonPaged)
{
    public double? UsedPercent => Total > 0 ? 100d * (Total - Available) / Total : null;
}

internal static class NativeMemory
{
    public static MemoryUsage ReadUsage()
    {
        if (!K32GetPerformanceInfo(out var data, (uint)Marshal.SizeOf<PerformanceInformation>()))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        long Bytes(nuint pages) => checked((long)((ulong)pages * data.PageSize));
        return new MemoryUsage(Bytes(data.PhysicalTotal), Bytes(data.PhysicalAvailable), Bytes(data.KernelNonPaged));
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

    [DllImport("kernel32.dll", SetLastError = true, ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool K32GetPerformanceInfo(out PerformanceInformation information, uint size);
}
