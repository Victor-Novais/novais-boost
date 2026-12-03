using System.Buffers.Binary;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class UsbPollingTests
{
    internal static byte[] Connection(UsbSpeed speed, params (byte Address, byte Attributes, byte Interval)[] pipes)
    {
        var buffer = new byte[UsbPolling.HeaderSize + pipes.Length * UsbPolling.PipeSize];
        BinaryPrimitives.WriteUInt32LittleEndian(buffer, 3);
        buffer[4] = 18;
        buffer[5] = 1;
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(12), 0x046D);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(14), 0xC547);
        buffer[23] = (byte)speed;
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(27), (uint)pipes.Length);
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(31), 1);
        for (var index = 0; index < pipes.Length; index++)
        {
            var pipe = buffer.AsSpan(UsbPolling.HeaderSize + index * UsbPolling.PipeSize);
            pipe[0] = 7;
            pipe[1] = 5;
            pipe[2] = pipes[index].Address;
            pipe[3] = pipes[index].Attributes;
            BinaryPrimitives.WriteUInt16LittleEndian(pipe[4..], 8);
            pipe[6] = pipes[index].Interval;
        }
        return buffer;
    }

    [Theory]
    [InlineData(UsbSpeed.Full, 1, 1000)]
    [InlineData(UsbSpeed.Full, 8, 125)]
    [InlineData(UsbSpeed.Low, 10, 100)]
    [InlineData(UsbSpeed.High, 1, 8000)]
    [InlineData(UsbSpeed.High, 4, 1000)]
    [InlineData(UsbSpeed.Super, 2, 4000)]
    public void IntervalBecomesPollingRateBySpeed(UsbSpeed speed, byte interval, double hz) =>
        Assert.Equal(hz, UsbPolling.PollingHz(speed, interval));

    [Theory]
    [InlineData(UsbSpeed.Full, 0)]
    [InlineData(UsbSpeed.High, 0)]
    [InlineData(UsbSpeed.High, 17)]
    public void InvalidIntervalsHaveNoRate(UsbSpeed speed, byte interval) => Assert.Null(UsbPolling.PollingHz(speed, interval));

    [Fact]
    public void ParsesTheConnectionAndUsesTheFastestInterruptInEndpoint()
    {
        var raw = Connection(UsbSpeed.Full, (0x81, 0x03, 1), (0x82, 0x03, 8), (0x01, 0x03, 1), (0x83, 0x02, 0));
        var connection = UsbPolling.Parse(raw)!;
        Assert.Equal(UsbSpeed.Full, connection.Speed);
        Assert.Equal(0x046D, connection.VendorId);
        Assert.Equal(0xC547, connection.ProductId);
        Assert.Equal(4, connection.Pipes.Count);
        Assert.Equal([true, true, false, false], connection.Pipes.Select(pipe => pipe.IsInterruptIn));
        Assert.Equal(1000, UsbPolling.DevicePollingHz(connection));
        Assert.Null(UsbPolling.DevicePollingHz(UsbPolling.Parse(Connection(UsbSpeed.Full, (0x01, 0x03, 1)))!));
    }

    [Fact]
    public void RejectsShortDisconnectedOrInconsistentBuffers()
    {
        Assert.Null(UsbPolling.Parse(new byte[10]));
        var disconnected = Connection(UsbSpeed.Full, (0x81, 0x03, 1));
        BinaryPrimitives.WriteUInt32LittleEndian(disconnected.AsSpan(31), 0);
        Assert.Null(UsbPolling.Parse(disconnected));
        var truncated = Connection(UsbSpeed.Full, (0x81, 0x03, 1), (0x82, 0x03, 1));
        Assert.Null(UsbPolling.Parse(truncated.AsSpan(0, truncated.Length - 1)));
        var badSpeed = Connection(UsbSpeed.Full, (0x81, 0x03, 1));
        badSpeed[23] = 9;
        Assert.Null(UsbPolling.Parse(badSpeed));
        var tooMany = Connection(UsbSpeed.Full);
        BinaryPrimitives.WriteUInt32LittleEndian(tooMany.AsSpan(27), 1000);
        Assert.Null(UsbPolling.Parse(tooMany));
    }
}
