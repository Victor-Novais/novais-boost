using System.Runtime.InteropServices;
using Microsoft.Win32.SafeHandles;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>A USB keyboard or mouse and where it is plugged: the hub's device interface path and the port number.</summary>
internal sealed record UsbInputDevice(string Name, UsbDeviceKind Kind, string HubPath, int Port);

internal interface IUsbTopology
{
    IReadOnlyList<UsbInputDevice> InputDevices();

    /// <summary>Raw IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX output, or null when the hub cannot be read.</summary>
    byte[]? Connection(string hubPath, int port);
}

/// <summary>F35.7: bInterval of every USB keyboard and mouse, read from its hub like USBView does. Read-only, no driver.</summary>
internal static class UsbPollingProbe
{
    public static IReadOnlyList<UsbPollingResult> Read(IUsbTopology? topology = null)
    {
        topology ??= WindowsUsbTopology.Instance;
        var results = new List<UsbPollingResult>();
        // One HID device can expose several keyboard or mouse collections; the USB port is what identifies it.
        foreach (var device in topology.InputDevices().DistinctBy(device => (device.HubPath, device.Port, device.Kind)))
        {
            var connection = topology.Connection(device.HubPath, device.Port) is { } raw ? UsbPolling.Parse(raw) : null;
            if (connection is not null)
                results.Add(new UsbPollingResult($"{device.Name} ({connection.VendorId:X4}:{connection.ProductId:X4})", device.Kind,
                    connection.Speed, UsbPolling.DevicePollingHz(connection)));
        }
        return results;
    }
}

internal sealed partial class WindowsUsbTopology : IUsbTopology
{
    public static readonly WindowsUsbTopology Instance = new();
    private static readonly Guid HubInterface = new("f18a0e88-c30c-11d0-8815-00a0c906bed8"); // GUID_DEVINTERFACE_USB_HUB
    private const uint IoctlConnectionInformationEx = 0x220448; // CTL_CODE(FILE_DEVICE_USB, 274, METHOD_BUFFERED, FILE_ANY_ACCESS)
    private const uint AddressProperty = 0x1D; // CM_DRP_ADDRESS: the port number for USB devices
    private const uint GenericWrite = 0x40000000, ShareWrite = 0x2, OpenExisting = 3;

    private WindowsUsbTopology() { }

    public IReadOnlyList<UsbInputDevice> InputDevices()
    {
        var devices = Wmi.Query("SELECT PNPDeviceID, Name, PNPClass FROM Win32_PnPEntity WHERE PNPClass = 'Keyboard' OR PNPClass = 'Mouse'",
            item => (Id: item["PNPDeviceID"] as string, Name: (item["Name"] as string ?? "?").Trim(), Class: item["PNPClass"] as string));
        var result = new List<UsbInputDevice>();
        foreach (var (id, name, deviceClass) in devices)
        {
            if (id is null || UsbParent(id) is not { } usb || HubPath(usb.Hub) is not { } hub)
                continue;
            result.Add(new UsbInputDevice(name, deviceClass == "Keyboard" ? UsbDeviceKind.Keyboard : UsbDeviceKind.Mouse, hub, usb.Port));
        }
        return result;
    }

    public byte[]? Connection(string hubPath, int port)
    {
        using var hub = CreateFileW(hubPath, GenericWrite, ShareWrite, IntPtr.Zero, OpenExisting, 0, IntPtr.Zero);
        if (hub.IsInvalid)
            return null;
        var buffer = new byte[UsbPolling.HeaderSize + UsbPolling.MaxPipes * UsbPolling.PipeSize];
        BitConverter.TryWriteBytes(buffer.AsSpan(0, 4), port);
        return DeviceIoControl(hub, IoctlConnectionInformationEx, buffer, buffer.Length, buffer, buffer.Length, out var returned, IntPtr.Zero)
            ? buffer[..returned] : null;
    }

    /// <summary>Walks up from a HID node to the USB device (not a composite interface, "MI_") and returns its hub and port.</summary>
    private static (string Hub, int Port)? UsbParent(string instanceId)
    {
        if (CM_Locate_DevNodeW(out var node, instanceId, 0) != 0)
            return null;
        for (var depth = 0; depth < 8; depth++)
        {
            if (CM_Get_Parent(out var parent, node, 0) != 0 || Id(parent) is not { } parentId)
                return null;
            if (Id(node) is { } id && id.StartsWith(@"USB\VID_", StringComparison.OrdinalIgnoreCase) && !id.Contains("&MI_", StringComparison.OrdinalIgnoreCase))
            {
                var size = 4u;
                var port = new byte[4];
                return CM_Get_DevNode_Registry_PropertyW(node, AddressProperty, out _, port, ref size, 0) == 0
                    ? (parentId, BitConverter.ToInt32(port)) : null;
            }
            node = parent;
        }
        return null;
    }

    private static string? HubPath(string hubInstanceId)
    {
        var guid = HubInterface;
        if (CM_Get_Device_Interface_List_SizeW(out var length, ref guid, hubInstanceId, 0) != 0 || length <= 1)
            return null;
        var buffer = new char[length];
        return CM_Get_Device_Interface_ListW(ref guid, hubInstanceId, buffer, length, 0) == 0
            ? new string(buffer).Split('\0', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() : null;
    }

    private static string? Id(uint node)
    {
        var buffer = new char[400];
        return CM_Get_Device_IDW(node, buffer, buffer.Length, 0) == 0 ? new string(buffer).TrimEnd('\0') : null;
    }

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Locate_DevNodeW(out uint node, string id, uint flags);

    [LibraryImport("cfgmgr32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Get_Parent(out uint parent, uint node, uint flags);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Get_Device_IDW(uint node, [Out] char[] buffer, int length, uint flags);

    [LibraryImport("cfgmgr32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Get_DevNode_Registry_PropertyW(uint node, uint property, out uint type, [Out] byte[] buffer, ref uint length, uint flags);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Get_Device_Interface_List_SizeW(out uint length, ref Guid guid, string? deviceId, uint flags);

    [LibraryImport("cfgmgr32.dll", StringMarshalling = StringMarshalling.Utf16)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial uint CM_Get_Device_Interface_ListW(ref Guid guid, string? deviceId, [Out] char[] buffer, uint length, uint flags);

    [LibraryImport("kernel32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static partial SafeFileHandle CreateFileW(string name, uint access, uint share, IntPtr security, uint creation, uint flags, IntPtr template);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DeviceIoControl(SafeFileHandle device, uint code, [In] byte[] input, int inputSize, [Out] byte[] output, int outputSize,
        out int returned, IntPtr overlapped);
}
