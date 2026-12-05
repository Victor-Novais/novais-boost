using System.Runtime.InteropServices;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App.Telemetry;

/// <summary>DXGI local-memory budget. DXGI is read-only and is available for WDDM adapters without vendor SDKs.</summary>
internal sealed class DxgiSource : ITelemetrySource
{
    private static readonly Guid FactoryId = new("770aae78-f26f-4dba-a829-253c83d1b387");
    private readonly List<(IDXGIAdapter3 Adapter, string Name)> _adapters = [];

    public static readonly TelemetrySourceDescriptor Description = new("dxgi", ["GP-14"],
        new(TimeSpan.FromMilliseconds(5), TimeSpan.FromMilliseconds(1)));

    public TelemetrySourceDescriptor Descriptor => Description;

    public bool Start()
    {
        if (!OperatingSystem.IsWindows())
            return false;
        if (_adapters.Count > 0)
            return true;
        try
        {
            var factoryId = FactoryId;
            var result = CreateDXGIFactory1(ref factoryId, out IDXGIFactory1 factory);
            if (result < 0)
                return false;
            try
            {
                for (uint index = 0; factory.EnumAdapters1(index, out IDXGIAdapter1 adapter) >= 0; index++)
                {
                    if (adapter.GetDesc1(out var description) >= 0 && adapter is IDXGIAdapter3 adapter3)
                        _adapters.Add((adapter3, description.Description.TrimEnd('\0')));
                    else
                        Marshal.ReleaseComObject(adapter);
                }
            }
            finally
            {
                Marshal.ReleaseComObject(factory);
            }
            return _adapters.Count > 0;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            Stop();
            return false;
        }
    }

    public IEnumerable<MetricSample> Sample(DateTimeOffset timestamp)
    {
        foreach (var (adapter, name) in _adapters)
        {
            var value = adapter.QueryVideoMemoryInfo(0, 0, out var info) >= 0 ? (double?)info.Budget : null;
            yield return ExistingMetrics.Number("GP-14", timestamp, value, "DXGI IDXGIAdapter3::QueryVideoMemoryInfo(Local)", name);
        }
    }

    public void Stop()
    {
        foreach (var (adapter, _) in _adapters)
            Marshal.ReleaseComObject(adapter);
        _adapters.Clear();
    }

    [DllImport("dxgi.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CreateDXGIFactory1(ref Guid riid, [MarshalAs(UnmanagedType.Interface)] out IDXGIFactory1 factory);

    [ComImport, Guid("770aae78-f26f-4dba-a829-253c83d1b387"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIFactory1
    {
        [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, nint data);
        [PreserveSig] int SetPrivateDataInterface(ref Guid name, [MarshalAs(UnmanagedType.Interface)] object unknown);
        [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, nint data);
        [PreserveSig] int GetParent(ref Guid riid, out nint parent);
        [PreserveSig] int EnumAdapters(uint index, out nint adapter);
        [PreserveSig] int MakeWindowAssociation(nint window, uint flags);
        [PreserveSig] int GetWindowAssociation(out nint window);
        [PreserveSig] int CreateSwapChain(nint device, nint description, out nint swapChain);
        [PreserveSig] int CreateSoftwareAdapter(nint module, out nint adapter);
        [PreserveSig] int EnumAdapters1(uint index, [MarshalAs(UnmanagedType.Interface)] out IDXGIAdapter1 adapter);
        [PreserveSig] bool IsCurrent();
    }

    [ComImport, Guid("29038f61-3839-4626-91fd-086879011a05"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter1
    {
        [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, nint data);
        [PreserveSig] int SetPrivateDataInterface(ref Guid name, nint unknown);
        [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, nint data);
        [PreserveSig] int GetParent(ref Guid riid, out nint parent);
        [PreserveSig] int EnumOutputs(uint index, out nint output);
        [PreserveSig] int GetDesc(nint description);
        [PreserveSig] int CheckInterfaceSupport(ref Guid interfaceName, out long userModeVersion);
        [PreserveSig] int GetDesc1(out AdapterDescription1 description);
    }

    [ComImport, Guid("645967a4-1392-4310-a798-8053ce3e93fd"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter3
    {
        // ComImport requires the inherited native slots to appear in declaration order.
        [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, nint data);
        [PreserveSig] int SetPrivateDataInterface(ref Guid name, nint unknown);
        [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, nint data);
        [PreserveSig] int GetParent(ref Guid riid, out nint parent);
        [PreserveSig] int EnumOutputs(uint index, out nint output);
        [PreserveSig] int GetDesc(nint description);
        [PreserveSig] int CheckInterfaceSupport(ref Guid interfaceName, out long userModeVersion);
        [PreserveSig] int GetDesc1(nint description);
        [PreserveSig] int GetDesc2(nint description);
        [PreserveSig] int RegisterHardwareContentProtectionTeardownStatusEvent(nint signal, out uint cookie);
        [PreserveSig] void UnregisterHardwareContentProtectionTeardownStatus(uint cookie);
        [PreserveSig] int QueryVideoMemoryInfo(uint nodeIndex, uint segmentGroup, out VideoMemoryInfo info);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct AdapterDescription1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubsystemId, Revision;
        public nint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public Luid AdapterLuid;
        public uint Flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)]
    private struct VideoMemoryInfo
    {
        public ulong Budget, CurrentUsage, AvailableForReservation, CurrentReservation;
    }
}
