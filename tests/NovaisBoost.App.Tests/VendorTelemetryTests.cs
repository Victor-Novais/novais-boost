using NovaisBoost.App;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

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

        var samples = source.Sample(At).ToArray();

        Assert.Equal(6, samples.Length);
        Assert.Equal(120, samples.Single(sample => sample.MetricId == "GP-08").Value);
        Assert.All(samples, sample => Assert.Equal(MetricQuality.Measured, sample.Quality));
    }

    [Fact]
    public void SensorBridgeMapDoesNotGuessUnknownLabels()
    {
        Assert.Equal("CP-08", SensorBridgeSource.Map(new SensorBridgeReading("CPU", "Package Power", "W", 80, "test")));
        Assert.Equal("RM-12", SensorBridgeSource.Map(new SensorBridgeReading("Memory", "Command Rate", "", 1, "test")));
        Assert.Null(SensorBridgeSource.Map(new SensorBridgeReading("GPU", "Mystery Reading", "", 1, "test")));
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
