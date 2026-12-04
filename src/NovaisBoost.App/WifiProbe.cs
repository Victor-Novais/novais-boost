using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Raw Native Wifi buffers of one adapter. A null result means the API did not answer for that query.</summary>
internal interface IWifiReader
{
    IReadOnlyList<Guid> ConnectedAdapters();
    byte[]? CurrentConnection(Guid adapter);
    int? Rssi(Guid adapter);
    int? Channel(Guid adapter);
    byte[]? BssList(Guid adapter);
}

/// <summary>F37.1 (NW-09): signal, band, channel and neighbours of the connected Wi-Fi adapter. Read-only; nothing is changed or scanned.</summary>
internal static class WifiProbe
{
    public static WifiReport? Read(IWifiReader? reader = null)
    {
        reader ??= WindowsWifiReader.Instance;
        foreach (var adapter in reader.ConnectedAdapters())
        {
            if (reader.CurrentConnection(adapter) is not { } attributes ||
                WifiAnalysis.ParseConnection(attributes, reader.Rssi(adapter), reader.Channel(adapter)) is not { } connection)
                continue;
            var networks = reader.BssList(adapter) is { } list ? WifiAnalysis.ParseBssList(list) : [];
            return new WifiReport(WifiAnalysis.WithBand(connection, networks), networks);
        }
        return null;
    }
}

internal sealed partial class WindowsWifiReader : IWifiReader
{
    public static readonly WindowsWifiReader Instance = new();

    // WLAN_INTF_OPCODE (wlanapi.h): current_connection = 7, channel_number = 8, rssi = 0x10000102.
    private const int CurrentConnectionOpcode = 7, ChannelOpcode = 8, RssiOpcode = 0x10000102;
    private const int AnyBssType = 3; // dot11_BSS_type_any

    private WindowsWifiReader() { }

    public IReadOnlyList<Guid> ConnectedAdapters()
    {
        var driver = new WindowsWifiDriver();
        if (!driver.TryOpen(out var handle))
            return [];
        try
        {
            return WifiScan.ParseConnected(driver.ReadInterfaces(handle));
        }
        finally
        {
            driver.Close(handle);
        }
    }

    public byte[]? CurrentConnection(Guid adapter) => Query(adapter, CurrentConnectionOpcode);

    public int? Rssi(Guid adapter) => Query(adapter, RssiOpcode) is { Length: >= 4 } data ? BitConverter.ToInt32(data) : null;

    public int? Channel(Guid adapter) => Query(adapter, ChannelOpcode) is { Length: >= 4 } data && BitConverter.ToUInt32(data) is > 0 and < 1000 and var channel
        ? (int)channel : null;

    public byte[]? BssList(Guid adapter)
    {
        var driver = new WindowsWifiDriver();
        if (!driver.TryOpen(out var handle))
            return null;
        try
        {
            if (WlanGetNetworkBssList(handle, ref adapter, IntPtr.Zero, AnyBssType, false, IntPtr.Zero, out var list) != 0)
                return null;
            try
            {
                // WLAN_BSS_LIST starts with dwTotalSize, which includes the header and every entry.
                var size = Marshal.ReadInt32(list);
                if (size < 8 || size > 4 * 1024 * 1024)
                    return null;
                var bytes = new byte[size];
                Marshal.Copy(list, bytes, 0, size);
                return bytes;
            }
            finally
            {
                WlanFreeMemory(list);
            }
        }
        finally
        {
            driver.Close(handle);
        }
    }

    private static byte[]? Query(Guid adapter, int opcode)
    {
        var driver = new WindowsWifiDriver();
        if (!driver.TryOpen(out var handle))
            return null;
        try
        {
            if (WlanQueryInterface(handle, ref adapter, opcode, IntPtr.Zero, out var size, out var data, out _) != 0)
                return null;
            try
            {
                if (size <= 0 || size > 64 * 1024)
                    return null;
                var bytes = new byte[size];
                Marshal.Copy(data, bytes, 0, size);
                return bytes;
            }
            finally
            {
                WlanFreeMemory(data);
            }
        }
        finally
        {
            driver.Close(handle);
        }
    }

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanQueryInterface(IntPtr handle, ref Guid interfaceGuid, int opCode, IntPtr reserved, out int dataSize, out IntPtr data,
        out int valueType);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanGetNetworkBssList(IntPtr handle, ref Guid interfaceGuid, IntPtr ssid, int bssType,
        [MarshalAs(UnmanagedType.Bool)] bool securityEnabled, IntPtr reserved, out IntPtr list);

    [LibraryImport("wlanapi.dll")]
    private static partial void WlanFreeMemory(IntPtr memory);
}
