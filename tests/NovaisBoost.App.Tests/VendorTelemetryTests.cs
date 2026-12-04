using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using System.Reflection;
using System.Runtime.InteropServices;

namespace NovaisBoost.App.Tests;

public sealed class VendorTelemetryTests
{
    private static readonly DateTimeOffset At = DateTimeOffset.UnixEpoch;

    [Fact]
    public void AdlxSourcePublishesOnlyItsDeclaredReadings()
    {
        var api = new FakeAdlx
        {
            Telemetry = [new VendorGpuReading("Radeon", 91, 2500, 1800, 70, 82, 210, 4L << 30, 45, 1050)]
        };
        var source = new AdlxSource(api);

        Assert.True(source.Start());
        var samples = source.Sample(At).ToArray();

        Assert.Equal(9, samples.Length);
        Assert.All(samples, sample => Assert.Contains(sample.MetricId, source.Descriptor.MetricIds));
        Assert.Equal(82, samples.Single(sample => sample.MetricId == "GP-06").Value);
        Assert.Equal(45, samples.Single(sample => sample.MetricId == "GP-07").Value);
        Assert.Equal(1.05, samples.Single(sample => sample.MetricId == "GP-10").Value);
        Assert.Equal(4L << 30, samples.Single(sample => sample.MetricId == "GP-13").Value);
    }

    [Fact]
    public void AmdSettingsUseTheSameInjectedBoundaryForReadAndWrite()
    {
        var api = new FakeAdlx();
        var amd = new AmdAdlx(api);

        Assert.True(amd.IsAvailable);
        Assert.False(amd.Read("AntiLag").Enabled);
        amd.Write("AntiLag", new AmdSettingState(true));
        Assert.True(amd.Read("AntiLag").Enabled);
    }

    [Fact]
    public void IgclSourceMapsReadOnlyTelemetryAndDoesNotWrite()
    {
        var source = new IgclSource(new FakeIgcl
        {
            Telemetry = [new VendorGpuReading("Arc", 88, 2200, 900, 65, PowerWatts: 120, VramUsedBytes: 2L << 30)]
        });

        Assert.True(source.Start());
        var samples = source.Sample(At).ToArray();
        source.Stop();

        Assert.Equal(6, samples.Length);
        Assert.Equal(120, samples.Single(sample => sample.MetricId == "GP-08").Value);
        Assert.All(samples, sample => Assert.Equal(MetricQuality.Measured, sample.Quality));
    }

    [Theory]
    [InlineData(20, 100, 60, 120, 2d)]
    [InlineData(20, 100, 20, 120, 0d)]
    [InlineData(20, 100, 60, 100, null)]
    [InlineData(20, 100, 19, 120, null)]
    public void IgclCountersRequireForwardTimeAndHandleResets(ulong oldValue, ulong oldTime, ulong newValue, ulong newTime, double? expected) =>
        Assert.Equal(expected, NativeIgclApi.Rate(oldValue, oldTime, newValue, newTime));

    [Fact]
    public void AdlxSettingsWaitForPhysicalValidationAndExposeOnlyDocumentedToggleSlots()
    {
        Assert.True(AdlxSession.Supports((2UL << 48) | 125));
        Assert.False(AdlxSession.Supports((2UL << 48) | 100));
        Assert.False(AdlxSession.Supports(3UL << 48));
        Assert.False(AdlxSession.Supports(1UL << 48));
        Assert.Equal((3, 5), AdlxSession.SettingSlots("AntiLag"));
        Assert.Equal((4, 8), AdlxSession.SettingSlots("Chill"));
        Assert.Equal((5, 7), AdlxSession.SettingSlots("Boost"));
        Assert.Equal((7, 5), AdlxSession.SettingSlots("EnhancedSync"));
        Assert.Throws<NotSupportedException>(() => AdlxSession.SettingSlots("HyprRx"));
        var api = new NativeAdlxApi();
        Assert.False(api.IsAvailable);
        Assert.Throws<NotSupportedException>(() => api.WriteSetting("AntiLag", new(true)));
    }

    [Fact]
    public void NativeSourcesTolerateAnUnavailableDriverOutsideWindows()
    {
        if (OperatingSystem.IsWindows())
            return;
        var amd = new NativeAdlxApi();
        var intel = new NativeIgclApi();
        Assert.False(amd.StartTelemetry());
        Assert.False(intel.StartTelemetry());
        Assert.Empty(amd.ReadTelemetry());
        Assert.Empty(intel.ReadTelemetry());
    }

    [Theory]
    [InlineData("InitArgs", 36)]
    [InlineData("DeviceProperties", 320, "Name", 88)]
    [InlineData("FrequencyProperties", 32)]
    [InlineData("FrequencyState", 56, "Actual", 40)]
    [InlineData("EngineProperties", 12)]
    [InlineData("TemperatureProperties", 24)]
    [InlineData("MemoryProperties", 32)]
    [InlineData("MemoryState", 24)]
    [InlineData("Counter", 24, "Timestamp", 16)]
    public void IgclManagedLayoutsMatchThePinnedX64Header(string structure, int size, string? field = null, int offset = 0)
    {
        if (IntPtr.Size != 8)
            return;
        var type = typeof(NativeIgclApi).GetNestedType(structure, BindingFlags.NonPublic)!;
        Assert.Equal(size, Marshal.SizeOf(type));
        if (field is not null)
            Assert.Equal(offset, Marshal.OffsetOf(type, field).ToInt32());
    }

    [Fact]
    public void SensorBridgeMapDoesNotGuessUnknownLabels()
    {
        Assert.Equal("CP-08", SensorBridgeSource.Map(new SensorBridgeReading("CPU", "Package Power", "W", 80, "test")));
        Assert.Equal("RM-12", SensorBridgeSource.Map(new SensorBridgeReading("Memory", "Command Rate", "", 1, "test")));
        Assert.Null(SensorBridgeSource.Map(new SensorBridgeReading("GPU", "Mystery Reading", "", 1, "test")));
    }

    [Theory]
    [InlineData("CPU", "CPU Package", "°C", "CP-10")]
    [InlineData("CPU", "Socket", "°C", "CP-09")]
    [InlineData("CPU", "PPT Limit", "%", "CP-12")]
    [InlineData("CPU", "EDC Limit", "%", "CP-13")]
    [InlineData("Radeon", "Junction", "°C", "GP-06")]
    [InlineData("GPU", "Memory Junction", "°C", "GP-07")]
    [InlineData("GPU", "GPU Core Voltage", "V", "GP-10")]
    [InlineData("RAM", "Memory Timing", "", "RM-07")]
    [InlineData("RAM", "tRCD", "", "RM-09")]
    [InlineData("RAM", "tRP", "", "RM-10")]
    [InlineData("RAM", "tRAS", "", "RM-11")]
    [InlineData("RAM", "IMC Clock", "MHz", "RM-15")]
    [InlineData("RAM", "Memory Gear", "", "RM-16")]
    public void BridgePublishesSupportedDimensionsWithTheirOriginalSource(string group, string name, string unit, string id)
    {
        var time = DateTimeOffset.UnixEpoch;
        var unavailable = new FakeBridge(false, []);
        var available = new FakeBridge(true, [new(group, name, unit, 42, "recorded LHM"), new("GPU", "unknown", "", 23, "recorded LHM")]);
        var source = new SensorBridgeSource(unavailable, available);

        Assert.True(source.Start());
        var sample = Assert.Single(source.Sample(time));
        Assert.Equal(id, sample.MetricId);
        Assert.Equal(time, sample.Timestamp);
        Assert.Equal(42, sample.Value);
        Assert.Equal("recorded LHM", sample.Source);
        Assert.Equal(group + " / " + name, sample.Dimension);
        Assert.Equal(0, unavailable.Reads);
        Assert.Equal(1, available.Reads);
        source.Stop();
        Assert.Empty(source.Sample(time));
    }

    [Fact]
    public void NoBridgeDoesNotInventSamples()
    {
        var bridge = new FakeBridge(false, []);
        var source = new SensorBridgeSource(bridge, bridge);
        Assert.False(source.Start());
        Assert.Empty(source.Sample(DateTimeOffset.UnixEpoch));
        Assert.Equal(0, bridge.Reads);
    }

    private sealed class FakeBridge(bool available, IReadOnlyList<SensorBridgeReading> readings) : ISensorBridge
    {
        public string Name => "fixture";
        public bool IsAvailable => available;
        public int Reads { get; private set; }
        public IReadOnlyList<SensorBridgeReading> Read()
        {
            Reads++;
            return readings;
        }
    }

    private sealed class FakeAdlx : IAdlxApi
    {
        private readonly Dictionary<string, AmdSettingState> _settings = new(StringComparer.Ordinal);
        public bool IsAvailable => true;
        public IReadOnlyList<VendorGpuReading> Telemetry { get; init; } = [];
        public IReadOnlyList<VendorGpuReading> ReadTelemetry() => Telemetry;
        public AmdSettingState ReadSetting(string feature) => _settings.GetValueOrDefault(feature, new(false));
        public void WriteSetting(string feature, AmdSettingState state) => _settings[feature] = state;
    }

    private sealed class FakeIgcl : IIgclApi
    {
        public bool IsAvailable => true;
        public IReadOnlyList<VendorGpuReading> Telemetry { get; init; } = [];
        public IReadOnlyList<VendorGpuReading> ReadTelemetry() => Telemetry;
    }
}
