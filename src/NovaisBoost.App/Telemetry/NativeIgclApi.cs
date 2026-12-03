using System.Runtime.InteropServices;
using System.Text;

namespace NovaisBoost.App.Telemetry;

// Read-only Intel Graphics Control Library 1.1 bindings. Sizes and version-0 layouts come from igcl_api.h.
internal sealed unsafe class NativeIgclApi(Func<IVendorGpuLibrary?>? open = null) : IIgclApi
{
    private const string DriverFile = "ControlLib.dll";
    private const int MaximumHandles = 64;
    private const uint ApiVersion = (1U << 16) | 1;
    private const uint UseLevelZero = 1;
    private const uint Success = 0;

    private readonly List<Adapter> _adapters = [];
    private IVendorGpuLibrary? _library;
    private nint _api;
    private delegate* unmanaged[Cdecl]<nint, uint> _close;
    private delegate* unmanaged[Cdecl]<nint, FrequencyState*, uint> _frequency;
    private delegate* unmanaged[Cdecl]<nint, double*, uint> _temperature;
    private delegate* unmanaged[Cdecl]<nint, MemoryState*, uint> _memory;
    private delegate* unmanaged[Cdecl]<nint, Counter*, uint> _activity, _energy;

    public bool IsAvailable => _adapters.Count != 0;
    internal static bool DriverDllPresent => VendorGpuLibrary.DriverPresent(DriverFile);

    public bool StartTelemetry()
    {
        StopTelemetry();
        _library = open is null ? VendorGpuLibrary.Open(DriverFile) : open();
        if (_library is null)
            return false;
        try
        {
            var init = Export("ctlInit");
            if (init == 0)
                return false;
            _close = (delegate* unmanaged[Cdecl]<nint, uint>)Export("ctlClose");
            var enumerate = Export("ctlEnumerateDevices");
            if (_close == null || enumerate == 0)
                return false;
            var args = new InitArgs { Size = (uint)sizeof(InitArgs), AppVersion = ApiVersion, Flags = UseLevelZero };
            nint api = 0;
            if (((delegate* unmanaged[Cdecl]<InitArgs*, nint*, uint>)init)(&args, &api) != Success || api == 0)
                return false;
            _api = api;
            if (args.SupportedVersion >> 16 != ApiVersion >> 16)
                return false;

            _frequency = (delegate* unmanaged[Cdecl]<nint, FrequencyState*, uint>)Export("ctlFrequencyGetState");
            _temperature = (delegate* unmanaged[Cdecl]<nint, double*, uint>)Export("ctlTemperatureGetState");
            _memory = (delegate* unmanaged[Cdecl]<nint, MemoryState*, uint>)Export("ctlMemoryGetState");
            _activity = (delegate* unmanaged[Cdecl]<nint, Counter*, uint>)Export("ctlEngineGetActivity");
            _energy = (delegate* unmanaged[Cdecl]<nint, Counter*, uint>)Export("ctlPowerGetEnergyCounter");
            var devices = Enumerate(_api, enumerate);
            for (var index = 0; index < devices.Length; index++)
                if (ReadAdapter(devices[index], index) is { } adapter)
                    _adapters.Add(adapter);
            return IsAvailable;
        }
        finally
        {
            if (!IsAvailable)
                StopTelemetry();
        }
    }

    public IReadOnlyList<VendorGpuReading> ReadTelemetry()
    {
        var output = new List<VendorGpuReading>(_adapters.Count);
        foreach (var adapter in _adapters)
        {
            var usage = ReadRate(adapter.Engine, _activity, ref adapter.Activity) * 100;
            if (usage > 100)
                usage = null;
            var power = ReadRate(adapter.Power, _energy, ref adapter.Energy);
            output.Add(new(adapter.Name, usage, Frequency(adapter.Core), Frequency(adapter.MemoryClock), Temperature(adapter.Temperature),
                PowerWatts: power, VramUsedBytes: MemoryUsed(adapter.Memory)));
        }
        return output;
    }

    public void StopTelemetry()
    {
        _adapters.Clear();
        if (_api != 0)
        {
            _ = _close(_api);
            _api = 0;
        }
        _library?.Dispose();
        _library = null;
    }

    private Adapter? ReadAdapter(nint handle, int index)
    {
        var properties = (delegate* unmanaged[Cdecl]<nint, DeviceProperties*, uint>)Export("ctlGetDeviceProperties");
        if (properties == null)
            return null;
        long luid = 0;
        var device = new DeviceProperties { Size = (uint)sizeof(DeviceProperties), DeviceId = (nint)(&luid), DeviceIdSize = sizeof(long) };
        if (properties(handle, &device) != Success || device.Type != 1 || device.VendorId != 0x8086)
            return null;

        var freqs = Enumerate(handle, Export("ctlEnumFrequencyDomains"));
        var frequencyProperties = Export("ctlFrequencyGetProperties");
        var engine = FindKind(Enumerate(handle, Export("ctlEnumEngineGroups")), Export("ctlEngineGetProperties"), 0);
        var temperature = FindTemperature(Enumerate(handle, Export("ctlEnumTemperatureSensors")));
        var power = Enumerate(handle, Export("ctlEnumPowerDomains"));
        var memory = FindLocalMemory(Enumerate(handle, Export("ctlEnumMemoryModules")));
        var nameBytes = new ReadOnlySpan<byte>(device.Name, 100);
        var terminator = nameBytes.IndexOf((byte)0);
        var name = Encoding.UTF8.GetString(terminator < 0 ? nameBytes : nameBytes[..terminator]);

        var adapter = new Adapter($"{(string.IsNullOrWhiteSpace(name) ? "Intel GPU" : name)} ({index + 1})",
            FindFrequency(freqs, frequencyProperties, 0), FindFrequency(freqs, frequencyProperties, 1),
            temperature, engine, power.Length == 1 ? power[0] : 0, memory);
        return (_frequency != null && (adapter.Core != 0 || adapter.MemoryClock != 0)) || (_temperature != null && temperature != 0)
            || (_memory != null && memory.Length != 0) || (_activity != null && engine != 0) || (_energy != null && adapter.Power != 0)
            ? adapter : null;
    }

    private static nint[] Enumerate(nint instance, nint function)
    {
        if (function == 0)
            return [];
        var call = (delegate* unmanaged[Cdecl]<nint, uint*, nint*, uint>)function;
        uint count = 0;
        if (call(instance, &count, null) != Success || count is 0 or > MaximumHandles)
            return [];
        var items = new nint[count];
        fixed (nint* values = items)
        {
            if (call(instance, &count, values) != Success || count > items.Length)
                return [];
        }
        return items.Take((int)count).Where(item => item != 0).Distinct().ToArray();
    }

    private static nint FindKind(IEnumerable<nint> handles, nint function, uint wanted)
    {
        if (function == 0)
            return 0;
        var call = (delegate* unmanaged[Cdecl]<nint, EngineProperties*, uint>)function;
        foreach (var handle in handles)
        {
            var properties = new EngineProperties { Size = (uint)sizeof(EngineProperties) };
            if (call(handle, &properties) == Success && properties.Type == wanted)
                return handle;
        }
        return 0;
    }

    private static nint FindFrequency(IEnumerable<nint> handles, nint function, uint wanted)
    {
        if (function == 0)
            return 0;
        var call = (delegate* unmanaged[Cdecl]<nint, FrequencyProperties*, uint>)function;
        foreach (var handle in handles)
        {
            var properties = new FrequencyProperties { Size = (uint)sizeof(FrequencyProperties) };
            if (call(handle, &properties) == Success && properties.Type == wanted)
                return handle;
        }
        return 0;
    }

    private nint FindTemperature(IEnumerable<nint> handles)
    {
        var call = (delegate* unmanaged[Cdecl]<nint, TemperatureProperties*, uint>)Export("ctlTemperatureGetProperties");
        if (call == null)
            return 0;
        foreach (var handle in handles)
        {
            var properties = new TemperatureProperties { Size = (uint)sizeof(TemperatureProperties) };
            if (call(handle, &properties) == Success && properties.Type == 1)
                return handle;
        }
        return 0;
    }

    private nint[] FindLocalMemory(IEnumerable<nint> handles)
    {
        var call = (delegate* unmanaged[Cdecl]<nint, MemoryProperties*, uint>)Export("ctlMemoryGetProperties");
        if (call == null)
            return [];
        var result = new List<nint>();
        foreach (var handle in handles)
        {
            var properties = new MemoryProperties { Size = (uint)sizeof(MemoryProperties) };
            if (call(handle, &properties) == Success && properties.Location == 1)
                result.Add(handle);
        }
        return result.ToArray();
    }

    private double? Frequency(nint handle)
    {
        var result = new FrequencyState { Size = (uint)sizeof(FrequencyState) };
        return handle != 0 && _frequency != null && _frequency(handle, &result) == Success && double.IsFinite(result.Actual)
            && result.Actual >= 0 ? result.Actual : null;
    }

    private double? Temperature(nint handle)
    {
        double result = 0;
        return handle != 0 && _temperature != null && _temperature(handle, &result) == Success && double.IsFinite(result)
            ? result : null;
    }

    private double? MemoryUsed(nint[] handles)
    {
        if (_memory == null || handles.Length == 0)
            return null;
        double allocated = 0;
        foreach (var handle in handles)
        {
            var result = new MemoryState { Size = (uint)sizeof(MemoryState) };
            if (_memory(handle, &result) != Success || result.SizeBytes == 0 || result.Free > result.SizeBytes)
                return null;
            allocated += result.SizeBytes - result.Free;
        }
        return allocated;
    }

    private static double? ReadRate(nint handle, delegate* unmanaged[Cdecl]<nint, Counter*, uint> read, ref Counter? previous)
    {
        var current = new Counter { Size = (uint)sizeof(Counter) };
        if (handle == 0 || read == null || read(handle, &current) != Success)
        {
            previous = null;
            return null;
        }
        var rate = previous is { } before ? Rate(before.Value, before.Timestamp, current.Value, current.Timestamp) : null;
        previous = current;
        return rate;
    }

    internal static double? Rate(ulong oldValue, ulong oldTime, ulong newValue, ulong newTime) =>
        newTime > oldTime && newValue >= oldValue ? (double)(newValue - oldValue) / (newTime - oldTime) : null;

    private nint Export(string name) => _library?.Export(name) ?? 0;

    private sealed class Adapter(string name, nint core, nint memoryClock, nint temperature, nint engine, nint power, nint[] memory)
    {
        public string Name { get; } = name;
        public nint Core { get; } = core;
        public nint MemoryClock { get; } = memoryClock;
        public nint Temperature { get; } = temperature;
        public nint Engine { get; } = engine;
        public nint Power { get; } = power;
        public nint[] Memory { get; } = memory;
        public Counter? Activity, Energy;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct InitArgs
    {
        public uint Size;
        public byte Version;
        public uint AppVersion, Flags, SupportedVersion;
        public fixed byte ApplicationUid[16];
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct DeviceProperties
    {
        public uint Size;
        public byte Version;
        public nint DeviceId;
        public uint DeviceIdSize, Type, Functions;
        public ulong DriverVersion, FirmwareMajor, FirmwareMinor, FirmwareBuild;
        public uint VendorId, PciDeviceId, Revision, EusPerSlice, SubslicesPerSlice, Slices;
        public fixed byte Name[100];
        public uint AdapterFlags, Frequency;
        public ushort Subsystem, SubsystemVendor;
        public byte Bus, Device, Function;
        public uint XeCores;
        public fixed byte Reserved[108];
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct FrequencyProperties
    {
        public uint Size;
        public byte Version;
        public uint Type;
        public byte CanControl;
        public double Min, Max;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct FrequencyState
    {
        public uint Size;
        public byte Version;
        public double Voltage, Request, Tdp, Efficient, Actual;
        public uint ThrottleReasons;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct EngineProperties
    {
        public uint Size;
        public byte Version;
        public uint Type;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct TemperatureProperties
    {
        public uint Size;
        public byte Version;
        public uint Type;
        public double Maximum;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MemoryProperties
    {
        public uint Size;
        public byte Version;
        public uint Type, Location;
        public ulong PhysicalSize;
        public int BusWidth, Channels;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct MemoryState
    {
        public uint Size;
        public byte Version;
        public ulong Free, SizeBytes;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct Counter
    {
        public uint Size;
        public byte Version;
        public ulong Value, Timestamp;
    }
}
