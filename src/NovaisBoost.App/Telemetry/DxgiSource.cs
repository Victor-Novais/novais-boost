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
        try
        {
            var factoryId = FactoryId;
            var result = CreateDXGIFactory1(ref factoryId, out IDXGIFactory1 factory);
            if (result < 0)
                return false;
            for (uint index = 0; factory.EnumAdapters1(index, out IDXGIAdapter1 adapter) >= 0; index++)
            {
                if (adapter is not IDXGIAdapter3 adapter3)
                {
                    Marshal.ReleaseComObject(adapter);
                    continue;
                }
                adapter3.GetDesc1(out var description);
                _adapters.Add((adapter3, description.Description.TrimEnd('\0')));
            }
            Marshal.ReleaseComObject(factory);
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

    [ComImport, Guid("7b7166ec-21c7-44ae-b21a-c9ae321ae369"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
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
    private interface IDXGIAdapter1 : IDXGIAdapter
    {
        [PreserveSig] int GetDesc1(out AdapterDescription1 description);
    }

    [ComImport, Guid("2411e7e1-12ac-4ccf-bd14-9798e8534dc0"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDXGIAdapter3 : IDXGIAdapter2
    {
        [PreserveSig] int QueryVideoMemoryInfo(uint nodeIndex, uint segmentGroup, out VideoMemoryInfo info);
        [PreserveSig] int SetVideoMemoryReservation(uint nodeIndex, uint segmentGroup, ulong reservation);
        [PreserveSig] int RegisterVideoMemoryBudgetChangeNotificationEvent(uint nodeIndex, nint eventHandle, out uint cookie);
        [PreserveSig] int UnregisterVideoMemoryBudgetChangeNotification(uint cookie);
    }

    private interface IDXGIAdapter : IDXGIObject
    {
        [PreserveSig] int EnumOutputs(uint index, out nint output);
        [PreserveSig] int GetDesc(out AdapterDescription description);
        [PreserveSig] int CheckInterfaceSupport(ref Guid interfaceName, out long userModeVersion);
    }

    private interface IDXGIAdapter2 : IDXGIAdapter1
    {
        [PreserveSig] int GetDesc2(out AdapterDescription2 description);
    }

    private interface IDXGIObject
    {
        [PreserveSig] int SetPrivateData(ref Guid name, uint dataSize, nint data);
        [PreserveSig] int SetPrivateDataInterface(ref Guid name, [MarshalAs(UnmanagedType.Interface)] object unknown);
        [PreserveSig] int GetPrivateData(ref Guid name, ref uint dataSize, nint data);
        [PreserveSig] int GetParent(ref Guid riid, out nint parent);
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct AdapterDescription1
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint VendorId, DeviceId, SubsystemId, Revision;
        public nint DedicatedVideoMemory, DedicatedSystemMemory, SharedSystemMemory;
        public Luid AdapterLuid;
        public uint Flags, GraphicsPreemptionGranularity, ComputePreemptionGranularity;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterDescription { public AdapterDescription1 Value; }
    [StructLayout(LayoutKind.Sequential)]
    private struct AdapterDescription2 { public AdapterDescription1 Value; }
    [StructLayout(LayoutKind.Sequential)]
    private struct Luid { public uint Low; public int High; }
    [StructLayout(LayoutKind.Sequential)]
    private struct VideoMemoryInfo
    {
        public ulong Budget, CurrentUsage, AvailableForReservation, CurrentReservation;
    }
}
