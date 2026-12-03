using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Tests;

public sealed class SchedulingTests
{
    [Fact]
    public void ReadyToRunDelaysAndMigrationsComeFromReadyThreadAndCSwitch()
    {
        var scheduling = new SchedulingAccumulator();
        scheduling.Switch(10, 0, 0);
        scheduling.Ready(10, 100);
        scheduling.Switch(10, 0, 150);
        scheduling.Ready(10, 1_000);
        scheduling.Switch(10, 3, 1_250);
        scheduling.Ready(20, 2_000);
        scheduling.Switch(20, 1, 2_010);
        scheduling.Switch(30, 2, 3_000);
        scheduling.Ready(40, 5_000);
        scheduling.Switch(40, 2, 4_000);
        scheduling.Switch(0, 1, 6_000);
        scheduling.Ready(0, 6_000);

        var report = scheduling.Build(TimeSpan.FromSeconds(2))!;
        Assert.Equal(6, report.ContextSwitches);
        Assert.Equal(3, report.ReadyToRunSamples);
        Assert.Equal((50 + 250 + 10) / 3d, report.ReadyToRunMeanMicroseconds, 9);
        Assert.Equal(50, report.ReadyToRunP50Microseconds, 9);
        Assert.Equal(250, report.ReadyToRunMaxMicroseconds);
        Assert.InRange(report.ReadyToRunP99Microseconds, 240, 250);
        Assert.Equal(1, report.Migrations);
        Assert.Equal(0.5, report.MigrationsPerSecond);
        Assert.Null(new SchedulingAccumulator().Build(TimeSpan.FromSeconds(1)));
        Assert.Null(scheduling.Build(TimeSpan.Zero));
    }

    [Fact]
    public void ReservoirKeepsMemoryBoundedAndTheMeanExact()
    {
        var scheduling = new SchedulingAccumulator(reservoirSize: 100);
        for (var thread = 1; thread <= 10_000; thread++)
        {
            scheduling.Ready(thread, thread * 10d);
            scheduling.Switch(thread, thread % 8, thread * 10d + thread % 100);
        }
        var report = scheduling.Build(TimeSpan.FromSeconds(10))!;
        Assert.Equal(10_000, report.ReadyToRunSamples);
        Assert.Equal(Enumerable.Range(1, 10_000).Average(thread => thread % 100), report.ReadyToRunMeanMicroseconds, 9);
        Assert.Equal(99, report.ReadyToRunMaxMicroseconds);
        Assert.InRange(report.ReadyToRunP50Microseconds, 30, 70);
    }

    [Fact]
    public void KernelReportCarriesSchedulingAndTheUsbControllerAndPublishesThem()
    {
        var accumulator = new KernelLatencyAccumulator();
        accumulator.Add(new KernelEvent(KernelEventKind.ImageLoad, 0x1000, Size: 0x1000, FileName: @"\SystemRoot\System32\drivers\USBXHCI.SYS"));
        accumulator.Add(new KernelEvent(KernelEventKind.ImageLoad, 0x5000, Size: 0x1000, FileName: @"\SystemRoot\System32\drivers\nvlddmkm.sys"));
        accumulator.Add(new KernelEvent(KernelEventKind.Isr, 0x1010, 80));
        accumulator.Add(new KernelEvent(KernelEventKind.Dpc, 0x1020, 120));
        accumulator.Add(new KernelEvent(KernelEventKind.Dpc, 0x5010, 400));
        accumulator.Add(new KernelEvent(KernelEventKind.ReadyThread, 0, ThreadId: 7, TimestampMicroseconds: 10));
        accumulator.Add(new KernelEvent(KernelEventKind.ContextSwitch, 0, ThreadId: 7, Processor: 2, TimestampMicroseconds: 40));
        var report = accumulator.Build(TimeSpan.FromSeconds(20));

        Assert.Equal(3, report.Events);
        Assert.Equal("USBXHCI.SYS", report.UsbController!.Module, ignoreCase: true);
        Assert.Equal(120, report.UsbController.MaxMicroseconds);
        Assert.Equal(30, report.Scheduling!.ReadyToRunP50Microseconds);

        var samples = ExistingMetrics.DriverLatency(report, DateTimeOffset.UnixEpoch).ToArray();
        var catalog = MetricCatalog.LoadEmbedded();
        Assert.All(samples, sample => Assert.Equal("etw-kernel", catalog.Find(sample.MetricId)!.Collector));
        Assert.Equal(0.12, samples.Single(sample => sample.MetricId == "LT-09").Value!.Value, 9);
        Assert.Equal(30, samples.Single(sample => sample.MetricId == "LT-12" && sample.Dimension == "p99").Value);
        Assert.Equal(30, samples.Single(sample => sample.MetricId == "CP-18").Value);
        Assert.Equal(0, samples.Single(sample => sample.MetricId == "CP-17").Value);

        var empty = new KernelLatencyAccumulator().Build(TimeSpan.FromSeconds(1));
        var none = ExistingMetrics.DriverLatency(empty, DateTimeOffset.UnixEpoch).ToArray();
        Assert.All(none, sample => Assert.Equal(MetricQuality.Unavailable, sample.Quality));
    }
}
