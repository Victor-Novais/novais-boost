using NovaisBoost.App.Telemetry;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class EncoderUsageSourceTests
{
    [Fact]
    public void DefaultMonitorIncludesTheCataloguedEncoderSource()
    {
        var source = Assert.Single(MonitorView.DefaultSources(), item => item.Descriptor.Id == "encoder-usage");

        Assert.Equal(MetricCollectors.Published["encoder-usage"], source.Descriptor.MetricIds);
        Assert.Equal(MetricState.Native, MetricCatalog.LoadEmbedded().Find("ST-01")?.State);
    }

    [Fact]
    public void EncoderSourcePublishesFakeNvmlAdlxAndPdhReadingsWithTheirOrigins()
    {
        var nvml = new NvmlEncoderUsageProvider(() => true,
            () => [new("NVIDIA RTX", 64, "NVML nvmlDeviceGetEncoderUtilization")]);
        var adlx = new AdlxEncoderUsageProvider(
            () => [new("AMD Radeon", 42, "AMD ADLX encoder metric (fake)")]);
        var pdhApi = new EncoderPdhFixture();
        var pdh = new PdhEncoderUsageProvider(pdhApi);
        var source = new EncoderUsageSource([nvml, adlx, pdh]);

        Assert.Equal("encoder-usage", source.Descriptor.Id);
        Assert.Equal(["ST-01"], source.Descriptor.MetricIds);
        Assert.True(source.Start());
        var samples = source.Sample(DateTimeOffset.UnixEpoch).ToArray();

        Assert.Equal(3, samples.Length);
        Assert.Contains(samples, sample => sample.Dimension == "NVIDIA RTX" && sample.Value == 64 && sample.Source.Contains("NVML", StringComparison.Ordinal));
        Assert.Contains(samples, sample => sample.Dimension == "AMD Radeon" && sample.Value == 42 && sample.Source.Contains("ADLX", StringComparison.Ordinal));
        Assert.Contains(samples, sample => sample.Dimension == "0x0000_0x1234/phys_0/eng_2" && sample.Value == 47 && sample.Source.Contains("PDH", StringComparison.Ordinal));

        source.Stop();
        source.Stop();
        Assert.Equal(1, pdhApi.Closes);
    }

    [Fact]
    public void AdlxWithoutEncoderSpecificApiDoesNotSubstituteWholeGpuUsage()
    {
        var provider = new AdlxEncoderUsageProvider();

        Assert.False(provider.Start());
        Assert.Empty(provider.Read());
    }

    private sealed class EncoderPdhFixture : IPdhApi
    {
        public int Closes { get; private set; }

        public bool Open(out nint query)
        {
            query = 1;
            return true;
        }

        public bool Add(nint query, string path, out nint counter)
        {
            Assert.Equal(EncoderUsageSource.PdhCounter, path);
            counter = 2;
            return true;
        }

        public bool Collect(nint query) => true;
        public double? Read(nint counter) => null;
        public void Close(nint query) => Closes++;

        public IReadOnlyList<(string Instance, double Value)>? ReadArray(nint counter) =>
        [
            ("pid_30_luid_0x0000_0x1234_phys_0_eng_2_engtype_VideoEncode", 22),
            ("pid_31_luid_0x0000_0x1234_phys_0_eng_2_engtype_VideoEncode", 25),
            ("pid_30_luid_0x0000_0x1234_phys_0_eng_3_engtype_3D", 100)
        ];
    }
}
