using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NovaisBoost.App.Telemetry;
using static NovaisBoost.App.Telemetry.NativeIgclApi;

namespace NovaisBoost.App.Tests;

public sealed unsafe class NativeIgclTests
{
    [Fact]
    public void ReadsAnArcAdapterAndReleasesIt()
    {
        var library = new Driver();
        var api = new NativeIgclApi(() => library);
        Assert.True(api.StartTelemetry());
        var first = Assert.Single(api.ReadTelemetry());
        var second = Assert.Single(api.ReadTelemetry());

        Assert.Equal("Arc (1)", second.Adapter);
        Assert.Equal(2200, second.CoreClockMhz);
        Assert.Equal(1900, second.MemoryClockMhz);
        Assert.Equal(62.5, second.TemperatureC);
        Assert.Equal(2048, second.VramUsedBytes);
        Assert.Null(first.UtilizationPercent);
        Assert.Null(first.PowerWatts);
        Assert.Equal(50, second.UtilizationPercent);
        Assert.Equal(100, second.PowerWatts);

        api.StopTelemetry();
        api.StopTelemetry();
        Assert.Empty(api.ReadTelemetry());
        Assert.Equal(1, library.Closes);
        Assert.Equal(1, library.Disposals);
    }

    [Theory]
    [InlineData("ctlInit")]
    [InlineData("ctlClose")]
    [InlineData("ctlEnumerateDevices")]
    [InlineData("ctlGetDeviceProperties")]
    public void IncompleteDriverReturnsUnavailableAndClosesResources(string missing)
    {
        var library = new Driver(missing);
        var api = new NativeIgclApi(() => library);
        Assert.False(api.StartTelemetry());
        Assert.Equal(missing == "ctlGetDeviceProperties" ? 1 : 0, library.Closes);
        Assert.Equal(1, library.Disposals);
        Assert.Empty(api.ReadTelemetry());
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void MissingSensorsAndCounterFailuresStayUnavailable(bool initialSampleValid)
    {
        var library = new Driver(failedSensors: true);
        var api = new NativeIgclApi(() => library);
        Assert.True(api.StartTelemetry());
        library.CountersFail = !initialSampleValid;
        Assert.Null(Assert.Single(api.ReadTelemetry()).PowerWatts);
        library.CountersFail = initialSampleValid;
        var sample = Assert.Single(api.ReadTelemetry());
        Assert.Null(sample.UtilizationPercent);
        Assert.Null(sample.PowerWatts);
        Assert.Null(sample.CoreClockMhz);
        Assert.Null(sample.TemperatureC);
        Assert.Null(sample.VramUsedBytes);
        api.StopTelemetry();
    }

    private sealed class Driver : IVendorGpuLibrary
    {
        [ThreadStatic] private static Driver? _active;
        private readonly string? _missing;
        private readonly bool _failedSensors;
        private ulong _activity, _power;
        public int Closes { get; private set; }
        public int Disposals { get; private set; }
        public bool CountersFail { get; set; }

        public Driver(string? missing = null, bool failedSensors = false)
        {
            _missing = missing;
            _failedSensors = failedSensors;
            _active = this;
        }

        public nint Export(string name) => name == _missing ? 0 : name switch
        {
            "ctlInit" => (nint)(delegate* unmanaged[Cdecl]<InitArgs*, nint*, uint>)&Initialize,
            "ctlClose" => (nint)(delegate* unmanaged[Cdecl]<nint, uint>)&Close,
            "ctlEnumerateDevices" or "ctlEnumEngineGroups" or "ctlEnumTemperatureSensors"
                or "ctlEnumPowerDomains" or "ctlEnumMemoryModules" => (nint)(delegate* unmanaged[Cdecl]<nint, uint*, nint*, uint>)&Enumerate,
            "ctlEnumFrequencyDomains" => (nint)(delegate* unmanaged[Cdecl]<nint, uint*, nint*, uint>)&EnumerateFrequencies,
            "ctlGetDeviceProperties" => (nint)(delegate* unmanaged[Cdecl]<nint, DeviceProperties*, uint>)&Device,
            "ctlFrequencyGetProperties" => (nint)(delegate* unmanaged[Cdecl]<nint, FrequencyProperties*, uint>)&FrequencyInfo,
            "ctlFrequencyGetState" => (nint)(delegate* unmanaged[Cdecl]<nint, FrequencyState*, uint>)&Clock,
            "ctlEngineGetProperties" => (nint)(delegate* unmanaged[Cdecl]<nint, EngineProperties*, uint>)&Engine,
            "ctlEngineGetActivity" => (nint)(delegate* unmanaged[Cdecl]<nint, Counter*, uint>)&Activity,
            "ctlTemperatureGetProperties" => (nint)(delegate* unmanaged[Cdecl]<nint, TemperatureProperties*, uint>)&TemperatureInfo,
            "ctlTemperatureGetState" => (nint)(delegate* unmanaged[Cdecl]<nint, double*, uint>)&Temperature,
            "ctlMemoryGetProperties" => (nint)(delegate* unmanaged[Cdecl]<nint, MemoryProperties*, uint>)&MemoryInfo,
            "ctlMemoryGetState" => (nint)(delegate* unmanaged[Cdecl]<nint, MemoryState*, uint>)&Memory,
            "ctlPowerGetEnergyCounter" => (nint)(delegate* unmanaged[Cdecl]<nint, Counter*, uint>)&Energy,
            _ => 0
        };

        public void Dispose()
        {
            Disposals++;
            _active = null;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Initialize(InitArgs* args, nint* result)
        {
            *result = 1;
            args->SupportedVersion = args->AppVersion;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Enumerate(nint handle, uint* count, nint* result)
        {
            *count = 1;
            if (result != null)
                result[0] = 2;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint EnumerateFrequencies(nint handle, uint* count, nint* result)
        {
            *count = 2;
            if (result != null)
            {
                result[0] = 2;
                result[1] = 3;
            }
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Close(nint handle)
        {
            _active!.Closes++;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Device(nint handle, DeviceProperties* device)
        {
            device->Type = 1;
            device->VendorId = 0x8086;
            "Arc"u8.CopyTo(new Span<byte>(device->Name, 100));
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint FrequencyInfo(nint handle, FrequencyProperties* frequency)
        {
            frequency->Type = handle == 2 ? 0U : 1U;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Clock(nint handle, FrequencyState* frequency)
        {
            frequency->Actual = _active!._failedSensors ? -1 : handle == 2 ? 2200 : 1900;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Engine(nint handle, EngineProperties* engine)
        {
            engine->Type = 0;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Activity(nint handle, Counter* activity)
        {
            if (_active!.CountersFail)
                return 1;
            activity->Timestamp = ++_active!._activity * 100;
            activity->Value = _active._activity * 50;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint TemperatureInfo(nint handle, TemperatureProperties* temp)
        {
            temp->Type = 1;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Temperature(nint handle, double* temp)
        {
            *temp = _active!._failedSensors ? double.NaN : 62.5;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint MemoryInfo(nint handle, MemoryProperties* memory)
        {
            memory->Location = 1;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Memory(nint handle, MemoryState* memory)
        {
            memory->SizeBytes = 4096;
            memory->Free = _active!._failedSensors ? 5000UL : 2048;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static uint Energy(nint handle, Counter* energy)
        {
            if (_active!.CountersFail)
                return 1;
            energy->Timestamp = ++_active!._power * 10;
            energy->Value = _active._power * 1000;
            return 0;
        }
    }
}
