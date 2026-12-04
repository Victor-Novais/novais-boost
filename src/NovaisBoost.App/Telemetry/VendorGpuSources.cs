using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal sealed record VendorGpuReading(string Adapter, double? UtilizationPercent = null, double? CoreClockMhz = null,
    double? MemoryClockMhz = null, double? TemperatureC = null, double? HotspotC = null, double? PowerWatts = null,
    double? VramUsedBytes = null, double? VramTemperatureC = null, double? VoltageMillivolts = null);

internal interface IAdlxApi
{
    bool IsAvailable { get; }
    bool StartTelemetry() => IsAvailable;
    void StopTelemetry() { }
    IReadOnlyList<VendorGpuReading> ReadTelemetry();
    AmdSettingState ReadSetting(string feature);
    void WriteSetting(string feature, AmdSettingState state);
}

/// <summary>ADLX reads through the driver when its compatible interfaces are available.</summary>
internal sealed class AdlxSource(IAdlxApi? api = null) : ITelemetrySource
{
    private static readonly string[] MetricIds = ["GP-01", "GP-02", "GP-03", "GP-05", "GP-06", "GP-07", "GP-08", "GP-10", "GP-13"];
    public static readonly TelemetrySourceDescriptor Description = new("adlx", MetricIds,
        new(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(3)));
    private readonly IAdlxApi _api = api ?? new NativeAdlxApi();

    public TelemetrySourceDescriptor Descriptor => Description;
    public bool Start() => _api.StartTelemetry();

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        foreach (var reading in _api.ReadTelemetry())
        {
            yield return ExistingMetrics.Number("GP-01", timestamp, reading.UtilizationPercent, "AMD ADLX performance monitoring", reading.Adapter);
            yield return ExistingMetrics.Number("GP-02", timestamp, reading.CoreClockMhz, "AMD ADLX GPU clock", reading.Adapter);
            yield return ExistingMetrics.Number("GP-03", timestamp, reading.MemoryClockMhz, "AMD ADLX memory clock", reading.Adapter);
            yield return ExistingMetrics.Number("GP-05", timestamp, reading.TemperatureC, "AMD ADLX GPU temperature", reading.Adapter);
            yield return ExistingMetrics.Number("GP-06", timestamp, reading.HotspotC, "AMD ADLX hotspot temperature", reading.Adapter);
            yield return ExistingMetrics.Number("GP-07", timestamp, reading.VramTemperatureC, "AMD ADLX VRAM temperature", reading.Adapter);
            yield return ExistingMetrics.Number("GP-08", timestamp, reading.PowerWatts, "AMD ADLX total board power", reading.Adapter);
            yield return ExistingMetrics.Number("GP-10", timestamp, reading.VoltageMillivolts / 1000, "AMD ADLX voltage", reading.Adapter);
            yield return ExistingMetrics.Number("GP-13", timestamp, reading.VramUsedBytes, "AMD ADLX VRAM usage", reading.Adapter);
        }
    }

    public void Stop() => _api.StopTelemetry();
}

internal interface IIgclApi
{
    bool IsAvailable { get; }
    bool StartTelemetry() => IsAvailable;
    void StopTelemetry() { }
    IReadOnlyList<VendorGpuReading> ReadTelemetry();
}

/// <summary>Intel Graphics Control Library is read-only here; the driver supplies its DLL and no binary is bundled.</summary>
internal sealed class IgclSource(IIgclApi? api = null) : ITelemetrySource
{
    private static readonly string[] MetricIds = ["GP-01", "GP-02", "GP-03", "GP-05", "GP-08", "GP-13"];
    public static readonly TelemetrySourceDescriptor Description = new("igcl", MetricIds,
        new(TimeSpan.FromMilliseconds(20), TimeSpan.FromMilliseconds(3)));
    private readonly IIgclApi _api = api ?? new NativeIgclApi();

    public TelemetrySourceDescriptor Descriptor => Description;
    public bool Start() => _api.StartTelemetry();

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        foreach (var reading in _api.ReadTelemetry())
        {
            yield return ExistingMetrics.Number("GP-01", timestamp, reading.UtilizationPercent, "Intel IGCL telemetry", reading.Adapter);
            yield return ExistingMetrics.Number("GP-02", timestamp, reading.CoreClockMhz, "Intel IGCL frequency", reading.Adapter);
            yield return ExistingMetrics.Number("GP-03", timestamp, reading.MemoryClockMhz, "Intel IGCL memory frequency", reading.Adapter);
            yield return ExistingMetrics.Number("GP-05", timestamp, reading.TemperatureC, "Intel IGCL temperature", reading.Adapter);
            yield return ExistingMetrics.Number("GP-08", timestamp, reading.PowerWatts, "Intel IGCL power", reading.Adapter);
            yield return ExistingMetrics.Number("GP-13", timestamp, reading.VramUsedBytes, "Intel IGCL memory", reading.Adapter);
        }
    }

    public void Stop() => _api.StopTelemetry();
}
