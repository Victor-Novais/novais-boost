using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using NovaisBoost.App.Telemetry;
using UnmanagedMemory = System.Runtime.InteropServices.NativeMemory;

namespace NovaisBoost.App.Tests;

public sealed unsafe class NativeAdlxTests
{
    [Fact]
    public void ReadsTheLatestRadeonSampleAndFreesEveryReferenceBeforeTerminating()
    {
        using var driver = new Driver();
        var api = new NativeAdlxApi(open: () => driver);
        Assert.True(api.StartTelemetry());
        var sample = Assert.Single(api.ReadTelemetry());
        Assert.Equal("Radeon (1)", sample.Adapter);
        Assert.Equal(30, sample.UtilizationPercent);
        Assert.Equal(2300, sample.CoreClockMhz);
        Assert.Equal(510, sample.VramUsedBytes / (1 << 20));
        Assert.Equal(80, sample.VramTemperatureC);
        Assert.Equal(1100, sample.VoltageMillivolts);
        api.StopTelemetry();
        Assert.Empty(api.ReadTelemetry());
        Assert.Equal(["start", "stop", "terminate", "unload"], driver.Events);
        Assert.Equal(6, driver.Releases);
    }

    [Fact]
    public void RejectsOtherRuntimeMajorVersionsBeforeInitializing()
    {
        using var driver = new Driver(version: 3UL << 48);
        var api = new NativeAdlxApi(open: () => driver);
        Assert.False(api.StartTelemetry());
        Assert.Equal(["unload"], driver.Events);
        Assert.Equal(0, driver.Releases);
    }

    [Theory]
    [InlineData("missing-export", false)]
    [InlineData("null-system", false)]
    [InlineData("missing-services", false)]
    [InlineData("no-adapters", false)]
    [InlineData("tracking-failed", false)]
    [InlineData("missing-history", true)]
    [InlineData("empty-history", true)]
    public void MissingNativeResourcesReleaseTheDriverWithoutPublishingSamples(string condition, bool starts)
    {
        using var driver = new Driver(condition: condition);
        var api = new NativeAdlxApi(open: () => driver);
        Assert.Equal(starts, api.StartTelemetry());
        Assert.Empty(api.ReadTelemetry());
        api.StopTelemetry();
        Assert.Equal(1, driver.Events.Count(item => item == "unload"));
    }

    [Fact]
    public void DocumentedToggleCanBeReadAndRevertedWithAnInjectedDriver()
    {
        var enabled = false;
        var factories = new List<Driver>();
        var api = new NativeAdlxApi(writesValidated: true, open: () =>
        {
            var driver = new Driver(enabled: enabled, onSet: next => enabled = next);
            factories.Add(driver);
            return driver;
        });
        try
        {
            var before = api.ReadSetting("AntiLag");
            Assert.False(before.Enabled);
            api.WriteSetting("AntiLag", new(true));
            Assert.True(api.ReadSetting("AntiLag").Enabled);
            api.WriteSetting("AntiLag", before);
            Assert.False(api.ReadSetting("AntiLag").Enabled);
        }
        finally
        {
            foreach (var driver in factories)
                driver.Dispose();
        }
    }

    private sealed class Driver : IVendorGpuLibrary
    {
        [ThreadStatic] private static Driver? _active;
        private readonly ulong _version;
        private readonly Action<bool>? _onSet;
        private readonly string? _condition;
        private bool _disposed;
        private bool _enabled;
        private readonly List<nint> _blocks = [];
        private readonly nint _system, _gpus, _gpu, _performance, _history, _metrics, _extended, _settings, _antiLag, _name;
        public List<string> Events { get; } = [];
        public int Releases { get; private set; }

        public Driver(ulong version = (2UL << 48) | 125, bool enabled = false, Action<bool>? onSet = null, string? condition = null)
        {
            _active = this;
            _version = version;
            _enabled = enabled;
            _onSet = onSet;
            _condition = condition;
            _name = Marshal.StringToHGlobalAnsi("Radeon");
            _system = Create();
            _gpus = Create();
            _gpu = Create();
            _performance = Create();
            _history = Create();
            _metrics = Create();
            _extended = Create();
            _settings = Create();
            _antiLag = Create();

            Set(_system, 1, (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&Gpus);
            Set(_system, 7, (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&Settings);
            Set(_system, 9, (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&Performance);
            foreach (var list in new[] { _gpus, _history })
            {
                Set(list, 3, (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&One);
                Set(list, 6, (nint)(delegate* unmanaged[Stdcall]<nint, uint>)&One);
                Set(list, 11, (nint)(delegate* unmanaged[Stdcall]<nint, uint, nint*, int>)&At);
            }
            Set(_gpu, 5, (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&Discrete);
            Set(_gpu, 7, (nint)(delegate* unmanaged[Stdcall]<nint, nint*, int>)&Name);
            Set(_performance, 11, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&Start);
            Set(_performance, 12, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&Stop);
            Set(_performance, 14, (nint)(delegate* unmanaged[Stdcall]<nint, nint, int, int, nint*, int>)&History);
            Set(_metrics, 2, (nint)(delegate* unmanaged[Stdcall]<nint, char*, nint*, int>)&Extended);
            Set(_metrics, 4, (nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&Usage);
            Set(_metrics, 5, (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&Clock);
            Set(_metrics, 6, (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&Missing);
            foreach (var slot in new[] { 7, 8, 10 })
                Set(_metrics, slot, (nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&Sensor);
            Set(_metrics, 12, (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&Vram);
            Set(_metrics, 13, (nint)(delegate* unmanaged[Stdcall]<nint, int*, int>)&Voltage);
            Set(_extended, 15, (nint)(delegate* unmanaged[Stdcall]<nint, double*, int>)&Sensor);
            Set(_settings, 3, (nint)(delegate* unmanaged[Stdcall]<nint, nint, nint*, int>)&AntiLag);
            Set(_antiLag, 3, (nint)(delegate* unmanaged[Stdcall]<nint, byte*, int>)&Supported);
            Set(_antiLag, 4, (nint)(delegate* unmanaged[Stdcall]<nint, byte*, int>)&Enabled);
            Set(_antiLag, 5, (nint)(delegate* unmanaged[Stdcall]<nint, byte, int>)&Enable);
        }

        public nint Export(string name) => name switch
        {
            "ADLXQueryFullVersion" => (nint)(delegate* unmanaged[Cdecl]<ulong*, int>)&Version,
            "ADLXInitialize" when _condition != "missing-export" => (nint)(delegate* unmanaged[Cdecl]<ulong, nint*, int>)&Initialize,
            "ADLXTerminate" => (nint)(delegate* unmanaged[Cdecl]<int>)&Terminate,
            _ => 0
        };

        private nint Create()
        {
            var table = (nint*)UnmanagedMemory.AllocZeroed(19, (nuint)sizeof(nint));
            var instance = (nint*)UnmanagedMemory.Alloc((nuint)sizeof(nint));
            *instance = (nint)table;
            _blocks.Add((nint)table);
            _blocks.Add((nint)instance);
            Set((nint)instance, 1, (nint)(delegate* unmanaged[Stdcall]<nint, int>)&Release);
            return (nint)instance;
        }

        private static void Set(nint instance, int slot, nint function) => (*(nint**)instance)[slot] = function;

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            Events.Add("unload");
            foreach (var block in _blocks)
                UnmanagedMemory.Free((void*)block);
            Marshal.FreeHGlobal(_name);
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static int Version(ulong* value) { *value = _active!._version; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static int Initialize(ulong version, nint* value)
        {
            *value = _active!._condition == "null-system" ? 0 : _active._system;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvCdecl)])]
        private static int Terminate() { _active!.Events.Add("terminate"); return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Release(nint instance) { _active!.Releases++; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Gpus(nint instance, nint* value) { *value = _active!._gpus; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Settings(nint instance, nint* value) { *value = _active!._settings; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Performance(nint instance, nint* value)
        {
            *value = _active!._condition == "missing-services" ? 0 : _active._performance;
            return 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static uint One(nint instance)
        {
            var driver = _active!;
            return (instance == driver._gpus && driver._condition == "no-adapters")
                || (instance == driver._history && driver._condition == "empty-history") ? 0U : 1U;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int At(nint instance, uint index, nint* value)
        {
            *value = instance == _active!._gpus ? _active._gpu : _active._metrics;
            return index == 0 ? 0 : 3;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Name(nint instance, nint* value) { *value = _active!._name; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Discrete(nint instance, int* value) { *value = 2; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Start(nint instance)
        {
            _active!.Events.Add("start");
            return _active._condition == "tracking-failed" ? 3 : 0;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Stop(nint instance) { _active!.Events.Add("stop"); return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int History(nint instance, nint gpu, int from, int to, nint* value)
        {
            *value = _active!._condition == "missing-history" ? 0 : _active._history;
            return from == 0 && to == 0 ? 0 : 3;
        }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Extended(nint instance, char* id, nint* value) { *value = _active!._extended; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Usage(nint instance, double* value) { *value = 30; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Clock(nint instance, int* value) { *value = 2300; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Missing(nint instance, int* value) => 3;

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Sensor(nint instance, double* value) { *value = 80; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Vram(nint instance, int* value) { *value = 510; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Voltage(nint instance, int* value) { *value = 1100; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int AntiLag(nint instance, nint gpu, nint* value) { *value = _active!._antiLag; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Supported(nint instance, byte* value) { *value = 1; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Enabled(nint instance, byte* value) { *value = _active!._enabled ? (byte)1 : (byte)0; return 0; }

        [UnmanagedCallersOnly(CallConvs = [typeof(CallConvStdcall)])]
        private static int Enable(nint instance, byte value)
        {
            var driver = _active!;
            driver._enabled = value != 0;
            driver._onSet?.Invoke(driver._enabled);
            return 0;
        }
    }
}
