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

internal interface IWifiReadBuffers
{
    int Query(nint handle, Guid adapter, int opcode, out int size, out nint data);
    int GetBssList(nint handle, Guid adapter, out nint data);
    void Free(nint data);
}

internal sealed class WindowsWifiReader(IWifiDriver driver, IWifiReadBuffers buffers) : IWifiReader
{
    public static readonly WindowsWifiReader Instance = new(new WindowsWifiDriver(), new WindowsWifiReadBuffers());

    // WLAN_INTF_OPCODE (wlanapi.h): current_connection = 7, channel_number = 8, rssi = 0x10000102.
    private const int CurrentConnectionOpcode = 7, ChannelOpcode = 8, RssiOpcode = 0x10000102;

    public IReadOnlyList<Guid> ConnectedAdapters()
    {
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
        if (!driver.TryOpen(out var handle))
            return null;
        try
        {
            if (buffers.GetBssList(handle, adapter, out var list) != 0 || list == 0)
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
                buffers.Free(list);
            }
        }
        finally
        {
            driver.Close(handle);
        }
    }

    private byte[]? Query(Guid adapter, int opcode)
    {
        if (!driver.TryOpen(out var handle))
            return null;
        try
        {
            if (buffers.Query(handle, adapter, opcode, out var size, out var data) != 0 || data == 0)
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
                buffers.Free(data);
            }
        }
        finally
        {
            driver.Close(handle);
        }
    }
}

internal sealed partial class WindowsWifiReadBuffers : IWifiReadBuffers
{
    private const int AnyBssType = 3; // dot11_BSS_type_any

    public int Query(nint handle, Guid adapter, int opcode, out int size, out nint data) =>
        WlanQueryInterface(handle, ref adapter, opcode, 0, out size, out data, out _);

    public int GetBssList(nint handle, Guid adapter, out nint data) =>
        WlanGetNetworkBssList(handle, ref adapter, 0, AnyBssType, false, 0, out data);

    public void Free(nint data) => WlanFreeMemory(data);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanQueryInterface(IntPtr handle, ref Guid interfaceGuid, int opCode, IntPtr reserved, out int dataSize, out IntPtr data,
        out int valueType);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanGetNetworkBssList(IntPtr handle, ref Guid interfaceGuid, IntPtr ssid, int bssType,
        [MarshalAs(UnmanagedType.Bool)] bool securityEnabled, IntPtr reserved, out IntPtr list);

    [LibraryImport("wlanapi.dll")]
    private static partial void WlanFreeMemory(IntPtr memory);
}
