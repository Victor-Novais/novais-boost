using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class BatteryTelemetryTests
{
    [Fact]
    public void MonitorKeepsTheLatestReadingAndStopsItsReader()
    {
        var reading = new BatteryTelemetryReading(PowerSource.Battery, 72, 38.5, 94, "fixture");
        var reader = new FakeReader(reading);
        var monitor = new BatteryTelemetryMonitor(reader);

        Assert.True(monitor.Start());
        monitor.Sample();

        Assert.Equal(reading, monitor.Latest);
        monitor.Dispose();
        Assert.Equal(1, reader.Stopped);
    }

    [Fact]
    public void WindowsReaderIsUnavailableOffWindowsWithoutCallingNativeCode()
    {
        var reader = new WindowsBatteryTelemetryReader();

        if (!OperatingSystem.IsWindows())
        {
            Assert.False(reader.Start());
            Assert.Null(reader.Read());
        }
    }

    private sealed class FakeReader(BatteryTelemetryReading reading) : IBatteryTelemetryReader
    {
        public int Stopped { get; private set; }
        public bool Start() => true;
        public BatteryTelemetryReading Read() => reading;
        public void Stop() => Stopped++;
    }
}
