using System.Buffers.Binary;

namespace NovaisBoost.Core;

/// <summary>USB_CONNECTION_SPEED from usbioctl.h. The hub reports SuperSpeed devices as High; both use microframes.</summary>
public enum UsbSpeed { Low = 0, Full = 1, High = 2, Super = 3 }

/// <summary>One open pipe: the endpoint descriptor fields that matter for polling (USB_PIPE_INFO).</summary>
public sealed record UsbPipe(byte EndpointAddress, byte Attributes, ushort MaxPacketSize, byte Interval)
{
    /// <summary>Interrupt transfer type (bmAttributes bits 0–1 = 3) on an IN endpoint (bEndpointAddress bit 7).</summary>
    public bool IsInterruptIn => (Attributes & 0x3) == 0x3 && (EndpointAddress & 0x80) != 0;
}

public sealed record UsbConnection(UsbSpeed Speed, ushort VendorId, ushort ProductId, IReadOnlyList<UsbPipe> Pipes);

/// <summary>F35.7: polling rate a USB keyboard or mouse asks the host for, read from its interrupt endpoint (bInterval).</summary>
public sealed record UsbPollingResult(string Name, UsbDeviceKind Kind, UsbSpeed Speed, double? PollingHz);

/// <summary>
/// Parses IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX output (usbioctl.h, byte-packed structures, as used by the
/// Windows-driver-samples USBView) and converts bInterval into a polling rate per the USB 2.0 specification (§9.6.6).
/// </summary>
public static class UsbPolling
{
    /// <summary>ConnectionIndex(4) + USB_DEVICE_DESCRIPTOR(18) + config(1) + Speed(1) + IsHub(1) + Address(2) + OpenPipes(4) + Status(4).</summary>
    public const int HeaderSize = 35;

    /// <summary>USB_ENDPOINT_DESCRIPTOR (7 bytes) + ScheduleOffset (4).</summary>
    public const int PipeSize = 11;

    public const int MaxPipes = 32;

    private const int DeviceConnected = 1;

    public static UsbConnection? Parse(ReadOnlySpan<byte> buffer)
    {
        if (buffer.Length < HeaderSize || BinaryPrimitives.ReadUInt32LittleEndian(buffer[31..]) != DeviceConnected)
            return null;
        var speed = buffer[23];
        var pipes = BinaryPrimitives.ReadUInt32LittleEndian(buffer[27..]);
        if (speed > (byte)UsbSpeed.Super || pipes > MaxPipes || buffer.Length < HeaderSize + pipes * PipeSize)
            return null;
        var list = new UsbPipe[pipes];
        for (var index = 0; index < pipes; index++)
        {
            var pipe = buffer.Slice(HeaderSize + index * PipeSize, PipeSize);
            list[index] = new UsbPipe(pipe[2], pipe[3], BinaryPrimitives.ReadUInt16LittleEndian(pipe[4..]), pipe[6]);
        }
        return new UsbConnection((UsbSpeed)speed, BinaryPrimitives.ReadUInt16LittleEndian(buffer[12..]),
            BinaryPrimitives.ReadUInt16LittleEndian(buffer[14..]), list);
    }

    /// <summary>
    /// Low/full speed: bInterval frames of 1 ms (1–255). High/super speed: 2^(bInterval−1) microframes of 125 µs (1–16).
    /// </summary>
    public static double? PollingHz(UsbSpeed speed, byte interval) => speed switch
    {
        UsbSpeed.Low or UsbSpeed.Full when interval >= 1 => 1000d / interval,
        UsbSpeed.High or UsbSpeed.Super when interval is >= 1 and <= 16 => 8000d / (1 << (interval - 1)),
        _ => null
    };

    /// <summary>Fastest interrupt IN endpoint of the device (a composite keyboard may also expose slower media keys).</summary>
    public static double? DevicePollingHz(UsbConnection connection) => connection.Pipes.Where(pipe => pipe.IsInterruptIn)
        .Select(pipe => PollingHz(connection.Speed, pipe.Interval)).OfType<double>().DefaultIfEmpty().Max() is var hz and > 0 ? hz : null;
}
