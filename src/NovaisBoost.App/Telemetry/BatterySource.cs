using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App.Telemetry;

internal interface IBatteryTelemetryReader
{
    bool Start();
    BatteryTelemetryReading? Read();
    void Stop();
}

/// <summary>Reads the Windows battery state without WMI or changing any power setting.</summary>
internal sealed class WindowsBatteryTelemetryReader : IBatteryTelemetryReader
{
    private const int SystemBatteryState = 5;
    private BatteryHealth? _health;

    public bool Start()
    {
        if (!OperatingSystem.IsWindows() || ReadNativeState() is null)
            return false;
        _health = ReadHealth();
        return true;
    }

    public BatteryTelemetryReading? Read()
    {
        var state = ReadNativeState();
        if (state is null)
            return null;
        var health = _health;
        var value = state.Value;
        var source = health is null
            ? "CallNtPowerInformation(SystemBatteryState)"
            : "CallNtPowerInformation(SystemBatteryState) + Win32_Battery";
        var powerSource = value.AcOnLine != 0 ? PowerSource.Ac : value.Discharging != 0 ? PowerSource.Battery : PowerSource.Unknown;
        int? charge = value.MaxCapacity > 0
            ? (int)Math.Clamp(Math.Round(100d * value.RemainingCapacity / value.MaxCapacity), 0, 100)
            : null;
        double? discharge = value.Discharging != 0 && value.Rate > 0 ? value.Rate / 1000d : null;
        int? runtime = value.EstimatedTime is > 0 and < uint.MaxValue
            ? (int)Math.Max(1, Math.Round(value.EstimatedTime / 60d)) : null;
        return new BatteryTelemetryReading(powerSource, charge, discharge, runtime, source)
        {
            BatteryStatus = health?.Status,
            WearPercent = health?.WearPercent,
            CycleCount = health?.CycleCount
        };
    }

    private static SystemBatteryStateInfo? ReadNativeState()
    {
        if (!OperatingSystem.IsWindows())
            return null;
        try
        {
            var result = CallNtPowerInformation(SystemBatteryState, IntPtr.Zero, 0, out var state,
                (uint)Marshal.SizeOf<SystemBatteryStateInfo>());
            if (result != 0 || state.BatteryPresent == 0)
                return null;
            return state;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static BatteryHealth? ReadHealth()
    {
        try
        {
            return Wmi.Query("SELECT BatteryStatus, EstimatedChargeRemaining, EstimatedRunTime, DesignCapacity, FullChargeCapacity, CycleCount FROM Win32_Battery",
                item =>
                {
                    int? Int(string name) => item[name] is null ? null : Convert.ToInt32(item[name], System.Globalization.CultureInfo.InvariantCulture);
                    var design = Int("DesignCapacity");
                    var full = Int("FullChargeCapacity");
                    return new BatteryHealth(Int("BatteryStatus"), Int("EstimatedChargeRemaining"), Int("EstimatedRunTime"), design,
                        full, Int("CycleCount"), BatteryHealth.Wear(design, full));
                }).FirstOrDefault();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    public void Stop() => _health = null;

    [DllImport("powrprof.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CallNtPowerInformation(int informationLevel, IntPtr input, uint inputLength,
        out SystemBatteryStateInfo output, uint outputLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemBatteryStateInfo
    {
        public byte AcOnLine, BatteryPresent, Charging, Discharging;
        private byte Spare0, Spare1, Spare2;
        public uint MaxCapacity, RemainingCapacity, Rate, EstimatedTime, DefaultAlert1, DefaultAlert2;
        public byte CriticalBias;
        private byte Spare3, Spare4, Spare5;
        public uint CapacityGranularity;
    }
}

/// <summary>Small lifecycle wrapper so monitor tests can provide deterministic battery readings.</summary>
internal sealed class BatteryTelemetryMonitor(IBatteryTelemetryReader reader) : IDisposable
{
    public BatteryTelemetryReading? Latest { get; private set; }

    public bool Start() => reader.Start();

    public void Sample()
    {
        try { Latest = reader.Read(); }
        catch (Exception error) when (error is not OutOfMemoryException) { Latest = null; }
    }

    public void Stop() => reader.Stop();

    public void Dispose() => Stop();
}
