using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

/// <summary>Physical memory and the standby list, read on every tick of the live monitor.</summary>
internal sealed class MemorySource(Func<MemoryUsage>? usage = null, Func<MemoryStats>? lists = null, Func<long?>? compressed = null)
    : ITelemetrySource
{
    public static readonly TelemetrySourceDescriptor Description = new("memory",
        Array.AsReadOnly(new[] { "RM-02", "RM-03", "RM-04", "RM-05", "RM-19", "RM-21" }),
        new(TimeSpan.FromMilliseconds(2), TimeSpan.FromMilliseconds(1)));
    private readonly Func<MemoryUsage> _usage = usage ?? NativeMemory.ReadUsage;
    private readonly Func<MemoryStats> _lists = lists ?? NativeMemory.ReadLists;
    private readonly Func<long?> _compressed = compressed ?? CompressedBytes;

    /// <summary>Working set of the "Memory Compression" process: the RAM the compression store occupies (RM-19).</summary>
    internal static long? CompressedBytes()
    {
        var processes = System.Diagnostics.Process.GetProcessesByName("Memory Compression");
        try
        {
            return processes.Length == 0 ? null : processes.Sum(process => process.WorkingSet64);
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start() => Try(() => (MemoryUsage?)_usage()) is not null;

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        var usage = Try(() => (MemoryUsage?)_usage());
        yield return ExistingMetrics.Number("RM-02", timestamp, usage?.Available, "GetPerformanceInfo");
        yield return ExistingMetrics.Number("RM-05", timestamp, usage?.UsedPercent, "GetPerformanceInfo");
        yield return ExistingMetrics.Number("RM-03", timestamp, usage?.CommitTotal, "GetPerformanceInfo CommitTotal");
        yield return ExistingMetrics.Number("RM-04", timestamp, usage?.CommitLimit, "GetPerformanceInfo CommitLimit");
        yield return ExistingMetrics.Number("RM-19", timestamp, Try(() => (long?)_compressed()), "Process \"Memory Compression\" working set");
        yield return ExistingMetrics.Number("RM-21", timestamp, Try(() => (MemoryStats?)_lists())?.StandbyBytes,
            "NtQuerySystemInformation SystemMemoryListInformation");
    }

    public void Stop() { }

    private static T? Try<T>(Func<T?> read)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return default;
        }
    }
}

/// <summary>F37.1: signal, standard, band and channel of the connected Wi-Fi adapter (NW-09). Inactive on a PC without Wi-Fi.</summary>
internal sealed class WifiSource(IWifiReader? reader = null) : ITelemetrySource
{
    public static readonly TelemetrySourceDescriptor Description = new("wifi", Array.AsReadOnly(new[] { "NW-09" }),
        new(TimeSpan.FromMilliseconds(30), TimeSpan.FromMilliseconds(5)));
    private readonly IWifiReader _reader = reader ?? WindowsWifiReader.Instance;

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start() => _reader.ConnectedAdapters().Count > 0;

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp) => [ExistingMetrics.Wifi(WifiProbe.Read(_reader), timestamp)];

    public void Stop() { }
}

/// <summary>NVIDIA sensors through NVML. Inactive without an NVIDIA driver.</summary>
internal sealed class NvmlSource(Func<IReadOnlyDictionary<string, GpuSensors>>? read = null) : ITelemetrySource
{
    public static readonly TelemetrySourceDescriptor Description = new("nvml",
        Array.AsReadOnly(new[] { "GP-01", "GP-02", "GP-03", "GP-04", "GP-05", "GP-08", "GP-09", "GP-11", "GP-12", "GP-13", "GP-15", "GP-16" }),
        new(TimeSpan.FromMilliseconds(40), TimeSpan.FromMilliseconds(5)));
    private readonly Func<IReadOnlyDictionary<string, GpuSensors>> _read = read ?? (() => Nvml.Read());

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start() => _read().Count > 0;

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        foreach (var (name, sensors) in _read())
        {
            const string source = "NVML";
            yield return ExistingMetrics.Number("GP-01", timestamp, sensors.HasUtilization ? sensors.UtilizationPercent : null, source, name);
            yield return ExistingMetrics.Number("GP-05", timestamp, sensors.HasTemperature ? sensors.TemperatureC : null, source, name);
            yield return ExistingMetrics.Number("GP-11", timestamp, sensors.HasClockReasons ? Flag(sensors.ThermalLimited) : null, source, name);
            yield return ExistingMetrics.Number("GP-12", timestamp, sensors.HasClockReasons ? Flag(sensors.PowerLimited) : null, source, name);
            yield return ExistingMetrics.Number("GP-13", timestamp, sensors.VramUsedBytes, "NVML nvmlDeviceGetMemoryInfo", name);
            foreach (var sample in ExistingMetrics.NvmlExtras(sensors, timestamp, name))
                yield return sample;
        }
    }

    public void Stop() { }

    private static double Flag(bool value) => value ? 1 : 0;
}
