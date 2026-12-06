using System.Diagnostics;
using System.Globalization;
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
        var usage = Try(global::NovaisBoost.Core.Strings.T("legacy.baeb4485ccd4b593"), NativeMemory.ReadUsage);
        var (modules, source) = ReadModules(ReadWmiMemory, ReadFirmwareMemory, log);
        if (modules.Count == 0 && usage is null)
            return null;
        return new MemoryInfo(usage?.Total ?? modules.Sum(module => module.CapacityBytes), usage?.Available ?? 0,
            modules, usage?.NonPaged ?? 0, source, usage is not null);
    }

    internal static (IReadOnlyList<MemoryModule> Modules, string? Source) ReadModules(
        Func<TimeSpan, MemoryModule[]> readWmi, Func<IReadOnlyList<MemoryModule>> readFirmware, IActionLog log)
    {
        var timer = Stopwatch.StartNew();
        IReadOnlyList<MemoryModule> firmware = [];
        try
        {
            // The firmware API is synchronous. Do not spend its timeout waiting for a shared thread-pool worker.
            firmware = Task.Factory.StartNew(readFirmware, CancellationToken.None, TaskCreationOptions.LongRunning, TaskScheduler.Default)
                .WaitAsync(TimeSpan.FromSeconds(1)).GetAwaiter().GetResult();
            if (firmware.Any(module => module.CanCheckProfile()))
                return (firmware, FirmwareMemorySource);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            log.Warning($"{FirmwareMemorySource}: {error.Message}");
        }

        var timeout = TimeSpan.FromSeconds(Math.Min(5, 6 - timer.Elapsed.TotalSeconds));
        try
        {
            if (timeout > TimeSpan.Zero)
            {
                var modules = Wmi.Within(() => readWmi(timeout), timeout);
                if (modules.Any(module => module.CanCheckProfile()) || modules.Length > firmware.Count ||
                    modules.Length == firmware.Count && modules.Count(HasLocator) > firmware.Count(HasLocator))
                    return (modules, WmiMemorySource);
            }
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            log.Warning($"{WmiMemorySource}: {error.Message}");
        }
        return (firmware, firmware.Count > 0 ? FirmwareMemorySource : null);

        static bool HasLocator(MemoryModule module) => module.Slot is not ("" or "?") || !string.IsNullOrWhiteSpace(module.Bank);
    }

    private static MemoryModule[] ReadWmiMemory(TimeSpan timeout) => Wmi.Query(MemoryQuery,
        item => new MemoryModule(
            ((string?)item["DeviceLocator"] ?? "?").Trim(),
            Convert.ToInt64(item["Capacity"] ?? 0L, CultureInfo.InvariantCulture),
            Convert.ToInt32(item["Speed"] ?? 0, CultureInfo.InvariantCulture),
            Convert.ToInt32(item["ConfiguredClockSpeed"] ?? 0, CultureInfo.InvariantCulture),
            SmbiosMemory.KindOf(Convert.ToInt32(item["SMBIOSMemoryType"] ?? 0, CultureInfo.InvariantCulture)),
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

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern uint GetSystemFirmwareTable(uint provider, uint table, [Out] byte[]? data, uint size);
}
