using System.Globalization;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

/// <summary>Reads cache metadata once per minute; the capture itself does not open or modify cache files.</summary>
internal sealed class ShaderCacheSource(IShaderCaches caches) : ITelemetrySource
{
    public static readonly TelemetrySourceDescriptor Description = new("shader-cache", Array.AsReadOnly(new[] { "SH-02" }),
        new(TimeSpan.FromMilliseconds(3), TimeSpan.FromMilliseconds(1)));
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(1);
    private ShaderCacheState _state = new([], false);
    private DateTimeOffset _lastRead;
    private bool _hasSampled;

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start()
    {
        _state = caches.Read(new ShaderCacheAction());
        _hasSampled = false;
        return true;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        if (!_hasSampled)
        {
            _lastRead = timestamp;
            _hasSampled = true;
        }
        else if (timestamp - _lastRead >= RefreshInterval)
        {
            _state = caches.Read(new ShaderCacheAction());
            _lastRead = timestamp;
        }

        var files = _state.Directories.Sum(directory => directory.Files);
        var bytes = _state.Directories.Sum(directory => directory.Bytes);
        var oldest = _state.Directories.Where(directory => directory.Files > 0)
            .Select(directory => directory.OldestFileUtc).DefaultIfEmpty(DateTime.MinValue).Min();
        int? ageDays = oldest == DateTime.MinValue ? null : Math.Max(0, (int)(timestamp.UtcDateTime - oldest).TotalDays);
        var value = _state.Directories.Length == 0
            ? Strings.T("shaderCache.metric.empty")
            : Strings.T("shaderCache.metric.summary", files, bytes.ToString("N0", CultureInfo.InvariantCulture),
                ageDays?.ToString(CultureInfo.InvariantCulture) ?? Strings.T("shaderCache.metric.ageUnknown"));
        yield return new MetricSample("SH-02", timestamp, null,
            "File metadata in conventional per-user cache directories; oldest-file age",
            MetricQuality.Measured, Text: value);
    }

    public void Stop() { }
}
