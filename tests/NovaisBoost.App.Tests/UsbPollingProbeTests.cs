using System.Buffers.Binary;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class UsbPollingProbeTests
{
    [Fact]
    public void ProbeReadsEachInputDeviceFromItsHubPortAndSkipsUnreadableOnes()
    {
        var topology = new FakeTopology();
        var results = UsbPollingProbe.Read(topology);
        Assert.Equal(2, results.Count);
        var keyboard = results.Single(result => result.Kind == UsbDeviceKind.Keyboard);
        Assert.Equal("Teclado gamer (0000:0000)", keyboard.Name);
        Assert.Equal(1000, keyboard.PollingHz);
        var mouse = results.Single(result => result.Kind == UsbDeviceKind.Mouse);
        Assert.Equal(UsbSpeed.High, mouse.Speed);
        Assert.Equal(8000, mouse.PollingHz);
        Assert.Equal([(@"\\?\hub#1", 2), (@"\\?\hub#1", 3), (@"\\?\hub#2", 1)], topology.Reads);
    }

    [WindowsFact]
    public void RealTopologyIsReadOnlyAndReturnsValidRates()
    {
        var results = UsbPollingProbe.Read();
        Assert.All(results, result =>
        {
            Assert.False(string.IsNullOrWhiteSpace(result.Name));
            if (result.PollingHz is { } hz)
                Assert.InRange(hz, 3.9, 8000);
        });
    }

    private sealed class FakeTopology : IUsbTopology
    {
        public List<(string, int)> Reads { get; } = [];

        public IReadOnlyList<UsbInputDevice> InputDevices() =>
        [
            new("Teclado gamer", UsbDeviceKind.Keyboard, @"\\?\hub#1", 2),
            new("Mouse 8K", UsbDeviceKind.Mouse, @"\\?\hub#1", 3),
            new("Leitor quebrado", UsbDeviceKind.Mouse, @"\\?\hub#2", 1),
            new("Teclado gamer", UsbDeviceKind.Keyboard, @"\\?\hub#1", 2)
        ];

        public byte[]? Connection(string hubPath, int port)
        {
            Reads.Add((hubPath, port));
            return (hubPath, port) switch
            {
                (@"\\?\hub#1", 2) => Build(UsbSpeed.Full, 1),
                (@"\\?\hub#1", 3) => Build(UsbSpeed.High, 1),
                _ => null
            };
        }

        private static byte[] Build(UsbSpeed speed, byte interval)
        {
            var buffer = new byte[UsbPolling.HeaderSize + UsbPolling.PipeSize];
            buffer[23] = (byte)speed;
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(27), 1);
            BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(31), 1);
            buffer[UsbPolling.HeaderSize + 2] = 0x81;
            buffer[UsbPolling.HeaderSize + 3] = 0x03;
            buffer[UsbPolling.HeaderSize + 6] = interval;
            return buffer;
        }
    }
}
