using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App.Telemetry;

internal sealed class NativeAdlxApi(bool writesValidated = false, Func<IVendorGpuLibrary?>? open = null) : IAdlxApi
{
    private AdlxSession? _session;

    // Writes stay disabled until the apply/revert gate has run on a physical Radeon.
    public bool IsAvailable => writesValidated && DriverDllPresent;
    public static bool DriverDllPresent => VendorGpuLibrary.DriverPresent(AdlxSession.DriverFile);

    public bool StartTelemetry()
    {
        StopTelemetry();
        var session = AdlxSession.Open(open);
        if (session is null)
            return false;
        if (!session.StartTelemetry())
        {
            session.Dispose();
            return false;
        }
        _session = session;
        return true;
    }

    public IReadOnlyList<VendorGpuReading> ReadTelemetry() => _session?.ReadTelemetry() ?? [];

    public void StopTelemetry()
    {
        _session?.Dispose();
        _session = null;
    }

    public AmdSettingState ReadSetting(string feature)
    {
        using var session = AdlxSession.Open(open) ?? throw new NotSupportedException(Strings.T("vendorGpu.adlxUnavailable"));
        return session.Setting(feature, null);
    }

    public void WriteSetting(string feature, AmdSettingState state)
    {
        if (!writesValidated)
            throw new NotSupportedException(Strings.T("vendorGpu.adlxWritesPending"));
        using var session = AdlxSession.Open(open) ?? throw new NotSupportedException(Strings.T("vendorGpu.adlxUnavailable"));
        if (session.Setting(feature, state) != state)
            throw new InvalidOperationException(Strings.T("vendorGpu.adlxFeature", feature));
    }
}

/// <summary>ADLX 2.0 C interfaces from SDK/Include. The borrowed system pointer lives until ADLXTerminate.</summary>
internal sealed unsafe class AdlxSession(IVendorGpuLibrary library, nint system, nint terminate) : IDisposable
{
    internal const string DriverFile = "amdadlx64.dll";
    private const ulong SdkVersion = (2UL << 48) | 125;
    private const int MaxAdapters = 32;
    private const int Success = 0;
    private const int AlreadyEnabled = 1;
    private const int ReleaseSlot = 1, QueryInterfaceSlot = 2;
    private const int ListSizeSlot = 3, ListEndSlot = 6, ListTypedAtSlot = 11;
    private const int SystemGpusSlot = 1, SystemSettingsSlot = 7, SystemPerformanceSlot = 9;
    private const int GpuTypeSlot = 5, GpuNameSlot = 7, DiscreteGpu = 2;
    private const int StartMonitoringSlot = 11, StopMonitoringSlot = 12, HistorySlot = 14;
    private const int UsageSlot = 4, CoreClockSlot = 5, MemoryClockSlot = 6, TemperatureSlot = 7;
    private const int HotspotSlot = 8, BoardPowerSlot = 10, VramSlot = 12, VoltageSlot = 13, VramTemperatureSlot = 15;

    private IVendorGpuLibrary? _library = library;
    private nint _performance;
    private bool _ownsTracking;
    private readonly List<(nint Gpu, string Name)> _adapters = [];

    public static AdlxSession? Open(Func<IVendorGpuLibrary?>? open)
    {
        var handle = open is null ? VendorGpuLibrary.Open(DriverFile) : open();
        if (handle is null)
            return null;
        var owned = false;
        try
        {
            var query = handle.Export("ADLXQueryFullVersion");
            var init = handle.Export("ADLXInitialize");
            var terminate = handle.Export("ADLXTerminate");
            if (query == 0 || init == 0 || terminate == 0)
                return null;

            ulong available = 0;
            if (((delegate* unmanaged[Cdecl]<ulong*, int>)query)(&available) != Success || !Supports(available))
                return null;

            nint system = 0;
            if (((delegate* unmanaged[Cdecl]<ulong, nint*, int>)init)(SdkVersion, &system) != Success)
                return null;
            if (system == 0)
            {
                _ = ((delegate* unmanaged[Cdecl]<int>)terminate)();
                return null;
            }
            owned = true;
            return new(handle, system, terminate);
        }
        finally
        {
            if (!owned)
                handle.Dispose();
        }
    }

    internal static bool Supports(ulong version) => version >> 48 == SdkVersion >> 48 && version >= SdkVersion;

    public bool StartTelemetry()
    {
        _performance = GetInterface(system, SystemPerformanceSlot);
        if (_performance == 0)
            return false;
        _adapters.AddRange(Adapters());
        if (_adapters.Count == 0)
            return false;
        var result = ((delegate* unmanaged[Stdcall]<nint, int>)Slot(_performance, StartMonitoringSlot))(_performance);
        _ownsTracking = result == Success;
        return result is Success or AlreadyEnabled;
    }

    public IReadOnlyList<VendorGpuReading> ReadTelemetry()
    {
        var readings = new List<VendorGpuReading>(_adapters.Count);
        foreach (var (gpu, name) in _adapters)
        {
            nint history = 0;
            var result = ((delegate* unmanaged[Stdcall]<nint, nint, int, int, nint*, int>)Slot(_performance, HistorySlot))
                (_performance, gpu, 0, 0, &history);
            if (result != Success || history == 0)
                continue;
            try
            {
                if (ListCount(history) == 0)
                    continue;
                uint end = ((delegate* unmanaged[Stdcall]<nint, uint>)Slot(history, ListEndSlot))(history);
                if (end == 0 || ListAt(history, end - 1) is not { } metrics)
                    continue;
                try { readings.Add(ReadMetrics(name, metrics)); }
                finally { Release(metrics); }
            }
            finally { Release(history); }
        }
        return readings;
    }

    public AmdSettingState Setting(string feature, AmdSettingState? requested)
    {
        var (interfaceSlot, setterSlot) = SettingSlots(feature);
        var adapters = Adapters();
        nint services = 0;
        nint featureHandle = 0;
        try
        {
            var discrete = adapters.Where(adapter => ReadInt(adapter.Gpu, GpuTypeSlot) == DiscreteGpu).ToArray();
            if (discrete.Length != 1 || (services = GetInterface(system, SystemSettingsSlot)) == 0)
                throw new NotSupportedException(Strings.T("vendorGpu.adlxUnavailable"));
            var result = ((delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)Slot(services, interfaceSlot))
                (services, discrete[0].Gpu, &featureHandle);
            if (result != Success || featureHandle == 0 || ReadBoolean(featureHandle, 3) != true)
                throw new NotSupportedException(Strings.T("vendorGpu.adlxFeature", feature));

            if (requested is not null)
            {
                result = ((delegate* unmanaged[Stdcall]<nint, byte, int>)Slot(featureHandle, setterSlot))
                    (featureHandle, requested.Enabled ? (byte)1 : (byte)0);
                if (result is not (Success or AlreadyEnabled))
                    throw new InvalidOperationException(Strings.T("vendorGpu.adlxFeature", feature));
            }
            return new(ReadBoolean(featureHandle, 4) ?? throw new NotSupportedException(Strings.T("vendorGpu.adlxFeature", feature)));
        }
        finally
        {
            Release(featureHandle);
            Release(services);
            foreach (var (gpu, _) in adapters)
                Release(gpu);
        }
    }

    internal static (int Interface, int Setter) SettingSlots(string feature) => feature switch
    {
        "AntiLag" => (3, 5),
        "Chill" => (4, 8),
        "Boost" => (5, 7),
        "EnhancedSync" => (7, 5),
        _ => throw new NotSupportedException(Strings.T("vendorGpu.adlxFeature", feature))
    };

    private List<(nint Gpu, string Name)> Adapters()
    {
        var result = new List<(nint, string)>();
        var list = GetInterface(system, SystemGpusSlot);
        if (list == 0)
            return result;
        try
        {
            var count = Math.Min(ListCount(list), MaxAdapters);
            for (uint index = 0; index < count; index++)
            {
                if (ListAt(list, index) is not { } gpu)
                    continue;
                nint name = 0;
                var ok = ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(gpu, GpuNameSlot))(gpu, &name) == Success;
                var label = ok ? Marshal.PtrToStringAnsi(name) : null;
                result.Add((gpu, $"{label ?? "AMD GPU"} ({index + 1})"));
            }
            return result;
        }
        finally { Release(list); }
    }

    private static VendorGpuReading ReadMetrics(string name, nint metrics)
    {
        nint extended = 0;
        var extendedName = "IADLXGPUMetrics1";
        fixed (char* id = extendedName)
        {
            var result = ((delegate* unmanaged[Stdcall]<nint, char*, nint*, int>)Slot(metrics, QueryInterfaceSlot))(metrics, id, &extended);
            if (result != Success)
                extended = 0;
        }
        try
        {
            return new VendorGpuReading(name, ReadDouble(metrics, UsageSlot), ReadInt(metrics, CoreClockSlot), ReadInt(metrics, MemoryClockSlot),
                ReadDouble(metrics, TemperatureSlot), ReadDouble(metrics, HotspotSlot), ReadDouble(metrics, BoardPowerSlot),
                ReadInt(metrics, VramSlot) * (double)(1 << 20), extended == 0 ? null : ReadDouble(extended, VramTemperatureSlot),
                ReadInt(metrics, VoltageSlot));
        }
        finally { Release(extended); }
    }

    private static nint Slot(nint instance, int index) => (*(nint**)instance)[index];
    private static uint ListCount(nint instance) => ((delegate* unmanaged[Stdcall]<nint, uint>)Slot(instance, ListSizeSlot))(instance);

    private static nint? ListAt(nint instance, uint index)
    {
        nint value = 0;
        return ((delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)Slot(instance, ListTypedAtSlot))(instance, index, &value) == Success
            && value != 0 ? value : null;
    }

    private static nint GetInterface(nint instance, int slot)
    {
        nint value = 0;
        return ((delegate* unmanaged[Stdcall]<nint, nint*, int>)Slot(instance, slot))(instance, &value) == Success ? value : 0;
    }

    private static double? ReadDouble(nint instance, int slot)
    {
        double value = 0;
        return ((delegate* unmanaged[Stdcall]<nint, double*, int>)Slot(instance, slot))(instance, &value) == Success
            && double.IsFinite(value) ? value : null;
    }

    private static int? ReadInt(nint instance, int slot)
    {
        int value = 0;
        return ((delegate* unmanaged[Stdcall]<nint, int*, int>)Slot(instance, slot))(instance, &value) == Success
            && value >= 0 ? value : null;
    }

    private static bool? ReadBoolean(nint instance, int slot)
    {
        byte value = 0;
        return ((delegate* unmanaged[Stdcall]<nint, byte*, int>)Slot(instance, slot))(instance, &value) == Success
            ? value != 0 : null;
    }

    private static void Release(nint instance)
    {
        if (instance != 0)
            _ = ((delegate* unmanaged[Stdcall]<nint, int>)Slot(instance, ReleaseSlot))(instance);
    }

    public void Dispose()
    {
        if (_library is null)
            return;
        if (_ownsTracking)
            _ = ((delegate* unmanaged[Stdcall]<nint, int>)Slot(_performance, StopMonitoringSlot))(_performance);
        foreach (var (gpu, _) in _adapters)
            Release(gpu);
        _adapters.Clear();
        Release(_performance);
        _ = ((delegate* unmanaged[Cdecl]<int>)terminate)();
        _library.Dispose();
        _library = null;
    }
}
