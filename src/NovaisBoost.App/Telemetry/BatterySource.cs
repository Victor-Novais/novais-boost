using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App.Telemetry;

internal interface IBatteryTelemetryReader
{
    bool Start();
    BatteryTelemetryReading? Read();
    void Stop();
}

internal readonly record struct NativeBatteryState(
    byte AcOnLine,
    byte BatteryPresent,
    byte Discharging,
    uint MaxCapacity,
    uint RemainingCapacity,
    int Rate,
    uint EstimatedTime);

/// <summary>Reads Windows battery state and one WMI health snapshot without changing any power setting.</summary>
internal sealed class WindowsBatteryTelemetryReader : IBatteryTelemetryReader
{
    private const int SystemBatteryState = 5;
    private readonly Func<NativeBatteryState?> _readNative;
    private readonly Func<BatteryHealth?> _readHealth;
    private BatteryHealth? _health;

    public WindowsBatteryTelemetryReader() : this(ReadNativeState, ReadHealth) { }

    internal WindowsBatteryTelemetryReader(Func<NativeBatteryState?> readNative, Func<BatteryHealth?> readHealth)
    {
        _readNative = readNative ?? throw new ArgumentNullException(nameof(readNative));
        _readHealth = readHealth ?? throw new ArgumentNullException(nameof(readHealth));
    }

    public bool Start()
    {
        try
        {
            var initial = _readNative();
            if (initial is null || initial.Value.BatteryPresent == 0)
                return false;
            try { _health = _readHealth(); }
            catch (Exception error) when (error is not OutOfMemoryException) { _health = null; }
            return true;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return false;
        }
    }

    public BatteryTelemetryReading? Read()
    {
        NativeBatteryState? state;
        try { state = _readNative(); }
        catch (Exception error) when (error is not OutOfMemoryException) { return null; }
        if (state is not { } value || value.BatteryPresent == 0)
            return null;
        var health = _health;
        var source = health is null
            ? "CallNtPowerInformation(SystemBatteryState)"
            : "CallNtPowerInformation(SystemBatteryState) + Win32_Battery";
        var powerSource = value.AcOnLine != 0 ? PowerSource.Ac : value.Discharging != 0 ? PowerSource.Battery : PowerSource.Unknown;
        int? charge = value.MaxCapacity > 0
            ? (int)Math.Clamp(Math.Round(100d * value.RemainingCapacity / value.MaxCapacity), 0, 100)
            : null;
        double? discharge = value.Discharging != 0 && value.Rate < 0 ? -(double)value.Rate / 1000d : null;
        int? runtime = value.EstimatedTime is > 0 and < uint.MaxValue
            ? (int)Math.Max(1, Math.Round(value.EstimatedTime / 60d)) : null;
        return new BatteryTelemetryReading(powerSource, charge, discharge, runtime, source)
        {
            BatteryStatus = health?.Status,
            WearPercent = health?.WearPercent,
            CycleCount = health?.CycleCount
        };
    }

    private static NativeBatteryState? ReadNativeState()
    {
        if (!OperatingSystem.IsWindows())
            return null;
        try
        {
            var result = CallNtPowerInformation(SystemBatteryState, IntPtr.Zero, 0, out var state,
                (uint)Marshal.SizeOf<SystemBatteryStateInfo>());
            if (result != 0 || state.BatteryPresent == 0)
                return null;
            return new NativeBatteryState(state.AcOnLine, state.BatteryPresent, state.Discharging, state.MaxCapacity,
                state.RemainingCapacity, unchecked((int)state.Rate), state.EstimatedTime);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static BatteryHealth? ReadHealth()
        => ReadHealth(() => Wmi.Query("SELECT BatteryStatus, EstimatedChargeRemaining, EstimatedRunTime, DesignCapacity, FullChargeCapacity, CycleCount FROM Win32_Battery",
            item => MapHealth(name => item[name])));

    internal static BatteryHealth? ReadHealth(Func<IEnumerable<BatteryHealth>> read)
    {
        try
        {
            return read().FirstOrDefault();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    internal static BatteryHealth MapHealth(Func<string, object?> read)
    {
        int? Int(string name) => read(name) is { } value
            ? Convert.ToInt32(value, System.Globalization.CultureInfo.InvariantCulture)
            : null;
        var design = Int("DesignCapacity");
        var full = Int("FullChargeCapacity");
        return new BatteryHealth(Int("BatteryStatus"), Int("EstimatedChargeRemaining"), Int("EstimatedRunTime"), design,
            full, Int("CycleCount"), BatteryHealth.Wear(design, full));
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
