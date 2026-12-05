using System.Buffers.Binary;
using System.IO.MemoryMappedFiles;
using System.Management;
using System.Text;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

internal sealed record SensorBridgeReading(string Group, string Name, string Unit, double Value, string Source);

internal interface ISensorBridge
{
    string Name { get; }
    bool IsAvailable { get; }
    IReadOnlyList<SensorBridgeReading> Read();
}

/// <summary>Optional read-only sensor bridge. It never starts, installs or configures either monitoring tool.</summary>
internal sealed class SensorBridgeSource(ISensorBridge? hwinfo = null, ISensorBridge? lhm = null) : ITelemetrySource
{
    public static readonly string[] MetricIds = MetricCollectors.Bridges["sensor-bridge"].ToArray();
    public static readonly TelemetrySourceDescriptor Description = new("sensor-bridge", MetricIds,
        new(TimeSpan.FromMilliseconds(15), TimeSpan.FromMilliseconds(4)));
    private readonly ISensorBridge[] _bridges = [hwinfo ?? new HwinfoBridge(), lhm ?? new LhmBridge()];
    private ISensorBridge? _active;

    public TelemetrySourceDescriptor Descriptor => Description;
    public bool Start()
    {
        _active = _bridges.FirstOrDefault(bridge => bridge.IsAvailable);
        return _active is not null;
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        var readings = _active?.Read() ?? [];
        foreach (var reading in readings)
            if (Map(reading) is { } mapped)
                yield return new MetricSample(mapped, timestamp, reading.Value, reading.Source, MetricQuality.Measured,
                    reading.Group + " / " + reading.Name);
    }

    public void Stop() => _active = null;

    internal static string? Map(SensorBridgeReading reading)
    {
        var text = (reading.Group + " " + reading.Name).ToLowerInvariant();
        return text switch
        {
            _ when ContainsAny(text, "power limit", "ppt limit") => "CP-12",
            _ when ContainsAny(text, "current limit", "edc limit", "tdc limit") => "CP-13",
            _ when ContainsAny(text, "package power", "cpu package power", "cpu ppt") => "CP-08",
            _ when ContainsAny(text, "cpu package", "cpu tctl", "cpu die", "cpu core") && reading.Unit.Contains('°') => "CP-10",
            _ when text.Contains("cpu") && reading.Unit.Contains('°') => "CP-09",
            _ when ContainsAny(text, "vram", "memory junction", "memory temperature") => "GP-07",
            _ when ContainsAny(text, "hot spot", "hotspot", "junction") && ContainsAny(text, "gpu", "radeon", "geforce") => "GP-06",
            _ when ContainsAny(text, "gpu core voltage", "gpu voltage", "vddc") => "GP-10",
            _ when ContainsAny(text, "memory timing", "timings") => "RM-07",
            _ when text.Contains("trcd") => "RM-09",
            _ when text.Contains("trp") => "RM-10",
            _ when text.Contains("tras") => "RM-11",
            _ when ContainsAny(text, "command rate", "cmd rate") => "RM-12",
            _ when ContainsAny(text, "memory controller clock", "imc clock") => "RM-15",
            _ when ContainsAny(text, "gear mode", "memory gear") => "RM-16",
            _ => null
        };
    }

    private static bool ContainsAny(string text, params string[] values) => values.Any(value => text.Contains(value, StringComparison.Ordinal));
}

/// <summary>HWiNFO Shared Memory v2 reader. The mapping is opened read-only and follows the published header strides.</summary>
internal sealed class HwinfoBridge : ISensorBridge
{
    private const string MappingName = "Global\\HWiNFO_SENS_SM2";
    private const string BridgeName = "HWiNFO Shared Memory";
    public string Name => BridgeName;
    public bool IsAvailable
    {
        get
        {
            if (!OperatingSystem.IsWindows())
                return false;
            try
            {
                using var mapping = MemoryMappedFile.OpenExisting(MappingName, MemoryMappedFileRights.Read);
                return true;
            }
            catch (FileNotFoundException) { return false; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    public IReadOnlyList<SensorBridgeReading> Read()
    {
        try
        {
            using var mapping = MemoryMappedFile.OpenExisting(MappingName, MemoryMappedFileRights.Read);
            using var stream = mapping.CreateViewStream(0, 0, MemoryMappedFileAccess.Read);
            if (stream.Length < 44 || stream.Length > int.MaxValue)
                return [];
            var buffer = new byte[checked((int)stream.Length)];
            stream.ReadExactly(buffer);
            return ParseSnapshot(buffer, DateTimeOffset.UtcNow);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return [];
        }
    }

    internal static IReadOnlyList<SensorBridgeReading> ParseSnapshot(byte[] buffer, DateTimeOffset now)
    {
        if (buffer.Length < 44)
            return [];
        var signature = BinaryPrimitives.ReadUInt32LittleEndian(buffer);
        if (signature != 0x53695748)
            return [];
        var version = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(4));
        var poll = BinaryPrimitives.ReadInt64LittleEndian(buffer.AsSpan(12));
        if (poll < now.AddSeconds(-8).ToUnixTimeSeconds() || poll > now.ToUnixTimeSeconds())
            return [];
        var sensorOffset = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(20));
        var sensorStride = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(24));
        var sensors = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(28));
        var readingOffset = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(32));
        var readingStride = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(36));
        var readings = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(40));
        var sensorNameOffset = version >= 2 ? 0x108u : 0x88u;
        var labelOffset = version >= 2 ? 0x13C : 0x8C;
        var unitOffset = version >= 2 ? 0x1BC : 0x10C;
        if (sensorStride < sensorNameOffset + 128 || readingStride < Math.Max(316, unitOffset + 16) || !Bounds(buffer, sensorOffset, sensorStride, sensors) ||
            !Bounds(buffer, readingOffset, readingStride, readings))
            return [];
        var groups = Enumerable.Range(0, checked((int)sensors)).ToDictionary(index => index,
            index => Text(buffer, checked((int)(sensorOffset + index * sensorStride + sensorNameOffset)), 128));
        var result = new List<SensorBridgeReading>();
        for (uint index = 0; index < readings; index++)
        {
            var offset = checked((int)(readingOffset + index * readingStride));
            var type = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset));
            var group = BinaryPrimitives.ReadUInt32LittleEndian(buffer.AsSpan(offset + 4));
            var value = BitConverter.Int64BitsToDouble(BinaryPrimitives.ReadInt64LittleEndian(buffer.AsSpan(offset + 0x11C)));
            if (type == 0 || !double.IsFinite(value) || !groups.TryGetValue((int)group, out var groupName))
                continue;
            result.Add(new(groupName, Text(buffer, offset + labelOffset, 128), Text(buffer, offset + unitOffset, 16), value, BridgeName));
        }
        return result;
    }

    private static bool Bounds(byte[] buffer, uint offset, uint stride, uint count) =>
        stride > 0 && (ulong)offset + (ulong)stride * count <= (ulong)buffer.Length;

    private static string Text(byte[] buffer, int offset, int length)
    {
        var end = Array.IndexOf(buffer, (byte)0, offset, length);
        return Encoding.UTF8.GetString(buffer, offset, (end < 0 ? length : end - offset)).Trim();
    }
}

/// <summary>LibreHardwareMonitor WMI bridge, used only when its already-running WMI provider is available.</summary>
internal sealed class LhmBridge : ISensorBridge
{
    public string Name => "LibreHardwareMonitor WMI";
    public bool IsAvailable
    {
        get
        {
            if (!OperatingSystem.IsWindows())
                return false;
            try
            {
                return Wmi.Query("SELECT Name FROM Sensor", item => item[nameof(SensorBridgeReading.Name)]?.ToString() ?? "",
                    @"root\LibreHardwareMonitor", TimeSpan.FromSeconds(1)).Length > 0;
            }
            catch (Exception error) when (error is not OutOfMemoryException) { return false; }
        }
    }

    public IReadOnlyList<SensorBridgeReading> Read()
    {
        try
        {
            return Wmi.Query("SELECT Name, SensorType, Value, Identifier, Parent FROM Sensor", item =>
                new SensorBridgeReading(item["Parent"]?.ToString() ?? "", item[nameof(SensorBridgeReading.Name)]?.ToString() ?? "",
                    item["SensorType"]?.ToString() ?? "", Convert.ToDouble(item["Value"] ?? double.NaN, System.Globalization.CultureInfo.InvariantCulture), Name),
                @"root\LibreHardwareMonitor", TimeSpan.FromSeconds(2)).Where(reading => double.IsFinite(reading.Value)).ToArray();
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return []; }
    }
}
