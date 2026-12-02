using System.ComponentModel;
using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed partial class WindowsHardwareProbe
{
    internal const string MemoryQuery = "SELECT DeviceLocator, BankLabel, Capacity, Speed, ConfiguredClockSpeed, SMBIOSMemoryType, Manufacturer, PartNumber FROM Win32_PhysicalMemory";
    internal const string WmiMemorySource = "Win32_PhysicalMemory";
    internal const string FirmwareMemorySource = "SMBIOS tipo 17";

    private MemoryInfo? ReadMemory()
    {
        var usage = Try("Uso da RAM (GetPerformanceInfo)", ReadMemoryUsage);
        var (modules, source) = ReadModules(ReadWmiMemory, () => Try(FirmwareMemorySource, ReadFirmwareMemory) ?? [], log);
        if (modules.Count == 0 && usage is null)
            return null;
        return new MemoryInfo(usage?.Total ?? modules.Sum(module => module.CapacityBytes), usage?.Available ?? 0,
            modules, usage?.NonPaged ?? 0, source, usage is not null);
    }

    internal static (IReadOnlyList<MemoryModule> Modules, string? Source) ReadModules(
        Func<TimeSpan, MemoryModule[]> readWmi, Func<IReadOnlyList<MemoryModule>> readFirmware, IActionLog log)
    {
        MemoryModule[] best = [];
        foreach (var seconds in new[] { 8, 12 })
        {
            try
            {
                var modules = readWmi(TimeSpan.FromSeconds(seconds));
                if (modules.Any(module => module.CanCheckProfile()))
                    return (modules, WmiMemorySource);
                if (modules.Length > best.Length)
                    best = modules;
                log.Warning($"{WmiMemorySource} sem velocidades configuradas (limite de {seconds} s).");
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Warning($"{WmiMemorySource} falhou (limite de {seconds} s): {error.Message}");
            }
        }
        var firmware = readFirmware();
        if (firmware.Any(module => module.CanCheckProfile()) || firmware.Count > best.Length)
            return (firmware, FirmwareMemorySource);
        return (best, best.Length > 0 ? WmiMemorySource : null);
    }

    private static MemoryModule[] ReadWmiMemory(TimeSpan timeout) => Wmi.Query(MemoryQuery,
        item => new MemoryModule(
            ((string?)item["DeviceLocator"] ?? "?").Trim(),
            Convert.ToInt64(item["Capacity"] ?? 0L),
            Convert.ToInt32(item["Speed"] ?? 0),
            Convert.ToInt32(item["ConfiguredClockSpeed"] ?? 0),
            SmbiosMemory.KindOf(Convert.ToInt32(item["SMBIOSMemoryType"] ?? 0)),
            ((string?)item["Manufacturer"])?.Trim(),
            ((string?)item["PartNumber"])?.Trim(),
            ((string?)item["BankLabel"])?.Trim()), timeout: timeout);

    private static IReadOnlyList<MemoryModule> ReadFirmwareMemory()
    {
        const uint rsmb = 0x52534D42; // 'RSMB'
        var length = GetSystemFirmwareTable(rsmb, 0, null, 0);
        if (length is < 8 or > 16 * 1024 * 1024)
            throw new InvalidOperationException(Strings.T("memory.firmwareUnavailable"));
        var buffer = new byte[length];
        var size = GetSystemFirmwareTable(rsmb, 0, buffer, length);
        if (size is 0 || size > length)
            throw new InvalidOperationException(Strings.T("memory.firmwareUnavailable"));
        return SmbiosMemory.Parse(buffer.AsSpan(0, (int)size));
    }

    private static MemoryUsage ReadMemoryUsage()
    {
        if (!K32GetPerformanceInfo(out var data, (uint)Marshal.SizeOf<PerformanceInformation>()))
            throw new Win32Exception(Marshal.GetLastWin32Error());
        long Bytes(nuint pages) => checked((long)((ulong)pages * data.PageSize));
        return new MemoryUsage(Bytes(data.PhysicalTotal), Bytes(data.PhysicalAvailable), Bytes(data.KernelNonPaged));
    }

    private sealed record MemoryUsage(long Total, long Available, long NonPaged);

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

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetSystemFirmwareTable(uint provider, uint table, [Out] byte[]? data, uint size);
}
