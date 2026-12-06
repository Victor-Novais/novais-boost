using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class EncoderUsageMetricsTests
{
    private static readonly DateTimeOffset At = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void PdhKeepsVideoEncodeAndSumsProcessesForOnePhysicalEngine()
    {
        var readings = EncoderUsageMetrics.FromPdh(
        [
            ("pid_10_luid_0x0000_0x1234_phys_0_eng_2_engtype_VideoEncode", 31d),
            ("pid_11_luid_0x0000_0x1234_phys_0_eng_2_engtype_VideoEncode", 28d),
            ("pid_10_luid_0x0000_0x1234_phys_0_eng_3_engtype_VideoEncode", 73d),
            ("pid_10_luid_0x0000_0x1234_phys_0_eng_0_engtype_3D", 99d),
            ("pid_10_luid_0x0000_0x1234_phys_0_eng_4_engtype_VideoDecode", 88d)
        ]);

        Assert.Equal(2, readings.Count);
        Assert.Equal(59, readings[0].Percent);
        Assert.Equal("0x0000_0x1234/phys_0/eng_2", readings[0].Adapter);
        Assert.Equal(73, readings[1].Percent);
    }

    [Fact]
    public void PdhClampsAggregateAndRejectsMalformedOrInvalidCounters()
    {
        var readings = EncoderUsageMetrics.FromPdh(
        [
            ("pid_1_luid_0x0000_0x1234_phys_0_eng_0_engtype_VideoEncode", 85d),
            ("pid_2_luid_0x0000_0x1234_phys_0_eng_0_engtype_VideoEncode", 45d),
            ("pid_3_luid_0x0000_0x1234_phys_0_eng_1_engtype_VideoEncode", double.NaN),
            ("invalid-instance", 90d),
            ("pid_4_luid_0x0000_0x1234_phys_0_eng_2_engtype_VideoEncode", -1d),
            ("pid_5_luid_0x0000_0x1234_phys_0_eng_3_engtype_VideoEncode", 101d)
        ]);

        var reading = Assert.Single(readings);
        Assert.Equal(100, reading.Percent);
    }

    [Fact]
    public void SamplesPreserveProviderAndAdapterAndReportMissingDataAsUnavailable()
    {
        var sample = Assert.Single(EncoderUsageMetrics.Samples([new("RTX", 68, "NVML encoder utilization")], At));
        Assert.Equal("ST-01", sample.MetricId);
        Assert.Equal(68, sample.Value);
        Assert.Equal("RTX", sample.Dimension);
        Assert.Equal("NVML encoder utilization", sample.Source);
        Assert.Equal(MetricQuality.Measured, sample.Quality);

        var unavailable = Assert.Single(EncoderUsageMetrics.Samples([new("RTX", 101, "invalid")], At));
        Assert.Null(unavailable.Value);
        Assert.Equal(MetricQuality.Unavailable, unavailable.Quality);
    }
}
