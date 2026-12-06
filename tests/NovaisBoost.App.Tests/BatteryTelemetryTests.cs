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

    [Fact]
    public void WindowsReaderNativeQueryIsReadOnlyAndMayReportUnavailable()
    {
        var reader = new WindowsBatteryTelemetryReader();
        var reading = reader.Read();

        if (!OperatingSystem.IsWindows())
        {
            Assert.Null(reading);
            return;
        }

        if (reading is null)
            return;

        Assert.Contains("CallNtPowerInformation(SystemBatteryState)", reading.Source, StringComparison.Ordinal);
        Assert.True(reading.PowerSource is PowerSource.Unknown or PowerSource.Ac or PowerSource.Battery);
        if (reading.ChargePercent is { } charge)
            Assert.InRange(charge, 0, 100);
        if (reading.DischargeWatts is { } watts)
            Assert.True(double.IsFinite(watts) && watts >= 0);
    }

    [Fact]
    public void BatteryReaderConvertsNativeAndHealthReadings()
    {
        var state = new NativeBatteryState(0, 1, 1, 50_000, 17_500, -38_500, 5_640);
        var health = new BatteryHealth(1, 35, 94, 60_000, 52_500, 321, 12.5);
        var reader = new WindowsBatteryTelemetryReader(() => state, () => health);

        Assert.True(reader.Start());
        var reading = Assert.IsType<BatteryTelemetryReading>(reader.Read());

        Assert.Equal(PowerSource.Battery, reading.PowerSource);
        Assert.Equal(35, reading.ChargePercent);
        Assert.Equal(38.5, reading.DischargeWatts);
        Assert.Equal(94, reading.EstimatedRuntimeMinutes);
        Assert.Equal(1, reading.BatteryStatus);
        Assert.Equal(12.5, reading.WearPercent);
        Assert.Equal(321, reading.CycleCount);
        Assert.Contains("Win32_Battery", reading.Source, StringComparison.Ordinal);

        reader.Stop();
        Assert.Equal("CallNtPowerInformation(SystemBatteryState)", reader.Read()!.Source);
    }

    [Fact]
    public void BatteryReaderDoesNotTreatAChargeRateAsDischargePower()
    {
        var reader = new WindowsBatteryTelemetryReader(
            () => new NativeBatteryState(0, 1, 1, 50_000, 17_500, 38_500, 5_640), () => null);

        Assert.True(reader.Start());
        Assert.Null(Assert.IsType<BatteryTelemetryReading>(reader.Read()).DischargeWatts);
    }

    [Fact]
    public void BatteryReaderMapsWmiHealthValuesAndLeavesMissingFieldsUnknown()
    {
        var values = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["BatteryStatus"] = (ushort)1,
            ["EstimatedChargeRemaining"] = (ushort)35,
            ["EstimatedRunTime"] = 94u,
            ["DesignCapacity"] = 60_000u,
            ["FullChargeCapacity"] = 52_500u,
            ["CycleCount"] = 321u
        };

        var health = WindowsBatteryTelemetryReader.MapHealth(name => values.GetValueOrDefault(name));

        Assert.Equal(new BatteryHealth(1, 35, 94, 60_000, 52_500, 321, 12.5), health);
        var missing = WindowsBatteryTelemetryReader.MapHealth(_ => null);
        Assert.Equal(new BatteryHealth(null, null, null, null, null, null, null), missing);
    }

    [Fact]
    public void BatteryReaderContainsWmiHealthQueryFailuresAndEmptyResults()
    {
        var expected = new BatteryHealth(1, 35, 94, 60_000, 52_500, 321, 12.5);

        Assert.Equal(expected, WindowsBatteryTelemetryReader.ReadHealth(() => [expected, expected with { Status = 2 }]));
        Assert.Null(WindowsBatteryTelemetryReader.ReadHealth(() => []));
        Assert.Null(WindowsBatteryTelemetryReader.ReadHealth(() => throw new InvalidOperationException("WMI fixture failure")));
    }

    [Fact]
    public void BatteryReaderKeepsMissingFieldsUnavailableAndHandlesMissingBattery()
    {
        var healthReads = 0;
        var absent = new WindowsBatteryTelemetryReader(() => null, () => { healthReads++; return null; });

        Assert.False(absent.Start());
        Assert.Null(absent.Read());
        Assert.Equal(0, healthReads);

        var notPresent = new WindowsBatteryTelemetryReader(
            () => new NativeBatteryState(0, 0, 0, 0, 0, 0, uint.MaxValue),
            () => { healthReads++; return null; });
        Assert.False(notPresent.Start());
        Assert.Null(notPresent.Read());
        Assert.Equal(0, healthReads);

        var unknown = new WindowsBatteryTelemetryReader(
            () => new NativeBatteryState(0, 1, 0, 0, 0, 0, uint.MaxValue),
            () => null);
        Assert.True(unknown.Start());
        var reading = Assert.IsType<BatteryTelemetryReading>(unknown.Read());
        Assert.Equal(PowerSource.Unknown, reading.PowerSource);
        Assert.Null(reading.ChargePercent);
        Assert.Null(reading.DischargeWatts);
        Assert.Null(reading.EstimatedRuntimeMinutes);
        Assert.Null(reading.WearPercent);
        Assert.Null(reading.CycleCount);
    }

    [Fact]
    public void BatteryReaderTreatsNativeAndHealthFailuresAsUnavailable()
    {
        var nativeFailure = new WindowsBatteryTelemetryReader(
            () => throw new InvalidOperationException("native fixture failure"), () => null);
        Assert.False(nativeFailure.Start());
        Assert.Null(nativeFailure.Read());

        var healthFailure = new WindowsBatteryTelemetryReader(
            () => new NativeBatteryState(1, 1, 0, 100, 70, 0, uint.MaxValue),
            () => throw new InvalidOperationException("WMI fixture failure"));
        Assert.True(healthFailure.Start());
        var reading = Assert.IsType<BatteryTelemetryReading>(healthFailure.Read());
        Assert.Equal(PowerSource.Ac, reading.PowerSource);
        Assert.Equal(70, reading.ChargePercent);
        Assert.Null(reading.BatteryStatus);
        Assert.Equal("CallNtPowerInformation(SystemBatteryState)", reading.Source);
    }

    [Fact]
    public void BatteryReaderReturnsUnavailableIfBatteryDisappearsAfterStart()
    {
        NativeBatteryState?[] states =
        [
            new NativeBatteryState(1, 1, 0, 100, 70, 0, 0),
            null,
            new NativeBatteryState(1, 0, 0, 100, 70, 0, 0)
        ];
        var next = 0;
        var reader = new WindowsBatteryTelemetryReader(() => states[next++], () => null);

        Assert.True(reader.Start());
        Assert.Null(reader.Read());
        Assert.Null(reader.Read());
    }

    [Fact]
    public void BatteryMonitorContainsReaderFailuresAndKeepsSamplingAvailable()
    {
        var monitor = new BatteryTelemetryMonitor(new ThrowingReader());

        Assert.True(monitor.Start());
        monitor.Sample();

        Assert.Null(monitor.Latest);
        monitor.Dispose();
    }

    private sealed class FakeReader(BatteryTelemetryReading reading) : IBatteryTelemetryReader
    {
        public int Stopped { get; private set; }
        public bool Start() => true;
        public BatteryTelemetryReading Read() => reading;
        public void Stop() => Stopped++;
    }

    private sealed class ThrowingReader : IBatteryTelemetryReader
    {
        public bool Start() => true;
        public BatteryTelemetryReading? Read() => throw new InvalidOperationException("fixture failure");
        public void Stop() { }
    }
}
