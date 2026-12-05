using System.Buffers.Binary;
using System.Text;
using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App.Tests;

public sealed class SharedSensorSnapshotTests
{
    private static readonly DateTimeOffset Now = DateTimeOffset.FromUnixTimeSeconds(10_000);

    [Theory]
    [InlineData(1, 264, 316, 136, 140, 268)]
    [InlineData(2, 392, 460, 264, 316, 444)]
    public void CurrentSnapshotsYieldOnlyValidReadingsFromTheirOwnRecords(int version, int groupStride, int readingStride,
        int groupName, int label, int unit)
    {
        const int header = 44;
        var firstReading = header + groupStride;
        var data = Header(version, groupStride, readingStride, 3);
        Encoding.UTF8.GetBytes("CPU fixture", data.AsSpan(header + groupName));
        Encoding.UTF8.GetBytes("CPU Package Power", data.AsSpan(firstReading + label));
        Encoding.UTF8.GetBytes("W", data.AsSpan(firstReading + unit));
        Write(data, firstReading, 1);
        BinaryPrimitives.WriteDoubleLittleEndian(data.AsSpan(firstReading + 0x11C), 54.5);
        Write(data, firstReading + readingStride, 1);
        BinaryPrimitives.WriteDoubleLittleEndian(data.AsSpan(firstReading + readingStride + 0x11C), double.NaN);
        Write(data, firstReading + 2 * readingStride, 1);
        Write(data, firstReading + 2 * readingStride + 4, 99);

        var reading = Assert.Single(HwinfoBridge.ParseSnapshot(data, Now));
        Assert.Equal(new SensorBridgeReading("CPU fixture", "CPU Package Power", "W", 54.5, "HWiNFO Shared Memory"), reading);
        Assert.Equal("CP-08", SensorBridgeSource.Map(reading));
        Assert.Empty(HwinfoBridge.ParseSnapshot(data[..^1], Now));
        Assert.Empty(HwinfoBridge.ParseSnapshot(data, Now.AddSeconds(9)));
        Assert.Empty(HwinfoBridge.ParseSnapshot(data, Now.AddSeconds(-1)));
    }

    [Fact]
    public void HeaderAndPerRecordBoundsAreCheckedBeforeReadingSensorNames()
    {
        Assert.Empty(HwinfoBridge.ParseSnapshot(new byte[43], Now));
        Assert.Empty(HwinfoBridge.ParseSnapshot(new byte[44], Now));
        Assert.Empty(HwinfoBridge.ParseSnapshot(Header(2, 264, 460, 1), Now));
        Assert.Empty(HwinfoBridge.ParseSnapshot(Header(2, 392, 316, 1), Now));
    }

    private static byte[] Header(int version, int sensorStride, int readingStride, int readings)
    {
        const int header = 44;
        var data = new byte[header + sensorStride + readingStride * readings];
        Write(data, 0, 0x53695748);
        Write(data, 4, version);
        BinaryPrimitives.WriteInt64LittleEndian(data.AsSpan(12), Now.ToUnixTimeSeconds());
        Write(data, 20, header);
        Write(data, 24, sensorStride);
        Write(data, 28, 1);
        Write(data, 32, header + sensorStride);
        Write(data, 36, readingStride);
        Write(data, 40, readings);
        return data;
    }

    private static void Write(byte[] data, int offset, int value) => BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(offset), value);
}
