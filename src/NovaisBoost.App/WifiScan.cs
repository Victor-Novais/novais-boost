using System.Buffers.Binary;
using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IWifiDriver
{
    bool TryOpen(out IntPtr handle);
    byte[]? ReadInterfaces(IntPtr handle);
    int SetBackgroundScan(IntPtr handle, Guid adapter, bool enabled);
    void Close(IntPtr handle);
}

/// <summary>Pauses Wi-Fi background scanning only on connected adapters and remembers which changes succeeded.</summary>
internal sealed class WifiScan(IWifiDriver driver)
{
    public static readonly WifiScan Windows = new(new WindowsWifiDriver());
    private readonly List<Guid> _paused = [];
    internal const int ListHeaderSize = 8;
    internal const int StateOffset = 16 + 512;
    internal const int ItemSize = StateOffset + sizeof(int);

    public int Pause(IActionLog log) => Set(false, ConnectedInterfaces(), log);

    public void Resume(IActionLog log)
    {
        if (_paused.Count == 0)
            return;
        Set(true, _paused.ToArray(), log);
        _paused.Clear();
    }

    private int Set(bool enabled, Guid[] interfaces, IActionLog log)
    {
        if (interfaces.Length == 0 || !driver.TryOpen(out var handle))
            return 0;
        var changed = 0;
        try
        {
            foreach (var adapter in interfaces)
            {
                var result = driver.SetBackgroundScan(handle, adapter, enabled);
                if (result != 0)
                {
                    log.Warning($"Guardian: não foi possível {(enabled ? "religar" : "pausar")} a varredura Wi-Fi (erro {result}).");
                    continue;
                }
                changed++;
                if (!enabled)
                    _paused.Add(adapter);
            }
        }
        finally { driver.Close(handle); }
        if (changed > 0)
            log.Info($"Guardian: varredura Wi-Fi em segundo plano {(enabled ? "religada" : "pausada")} em {changed} adaptador(es).");
        return changed;
    }

    private Guid[] ConnectedInterfaces()
    {
        if (!driver.TryOpen(out var handle))
            return [];
        try { return ParseConnected(driver.ReadInterfaces(handle)); }
        finally { driver.Close(handle); }
    }

    internal static Guid[] ParseConnected(ReadOnlySpan<byte> list)
    {
        if (list.Length < ListHeaderSize)
            return [];
        var count = BinaryPrimitives.ReadInt32LittleEndian(list);
        if (count < 0 || count > (list.Length - ListHeaderSize) / ItemSize)
            return [];

        var connected = new List<Guid>();
        for (var index = 0; index < count; index++)
        {
            var adapter = list.Slice(ListHeaderSize + index * ItemSize, ItemSize);
            if (BinaryPrimitives.ReadInt32LittleEndian(adapter[StateOffset..]) == 1) // wlan_interface_state_connected
                connected.Add(new Guid(adapter[..16]));
        }
        return connected.ToArray();
    }
}

internal sealed partial class WindowsWifiDriver : IWifiDriver
{
    private const int BackgroundScanEnabled = 2;

    public bool TryOpen(out IntPtr handle) => WlanOpenHandle(2, IntPtr.Zero, out _, out handle) == 0;
    public void Close(IntPtr handle) => _ = WlanCloseHandle(handle, IntPtr.Zero);

    public byte[]? ReadInterfaces(IntPtr handle)
    {
        if (WlanEnumInterfaces(handle, IntPtr.Zero, out var list) != 0)
            return null;
        try
        {
            // WLAN_INTERFACE_INFO_LIST: count, index, then GUID + WCHAR[256] + state for each adapter.
            var count = Marshal.ReadInt32(list);
            if (count < 0 || count > (int.MaxValue - WifiScan.ListHeaderSize) / WifiScan.ItemSize)
                return null;
            var bytes = new byte[WifiScan.ListHeaderSize + count * WifiScan.ItemSize];
            Marshal.Copy(list, bytes, 0, bytes.Length);
            return bytes;
        }
        finally { WlanFreeMemory(list); }
    }

    public unsafe int SetBackgroundScan(IntPtr handle, Guid adapter, bool enabled)
    {
        var value = enabled ? 1 : 0;
        return WlanSetInterface(handle, ref adapter, BackgroundScanEnabled, sizeof(int), (IntPtr) (&value), IntPtr.Zero);
    }

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanOpenHandle(int clientVersion, IntPtr reserved, out int negotiatedVersion, out IntPtr handle);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanCloseHandle(IntPtr handle, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanEnumInterfaces(IntPtr handle, IntPtr reserved, out IntPtr list);

    [LibraryImport("wlanapi.dll")]
    private static partial int WlanSetInterface(IntPtr handle, ref Guid interfaceGuid, int opCode, int dataSize, IntPtr data, IntPtr reserved);

    [LibraryImport("wlanapi.dll")]
    private static partial void WlanFreeMemory(IntPtr memory);
}
