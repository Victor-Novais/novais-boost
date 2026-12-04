using System.Diagnostics;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IGuardianProcess : IDisposable
{
    int Id { get; }
    string Name { get; }
    ProcessPriorityClass Priority { get; set; }
    TimeSpan CpuTime { get; }
    long WorkingSetBytes { get; }
}

internal interface IGuardianRuntime
{
    bool OnBattery => false;
    PowerSource PowerSource => OnBattery ? NovaisBoost.Core.PowerSource.Battery : NovaisBoost.Core.PowerSource.Ac;
    IReadOnlyList<uint> BackgroundSets();
    IReadOnlyList<uint> GameSets();
    bool DualCcdX3d { get; }
    bool CanUseDesktopPlan { get; }
    IEnumerable<IGuardianProcess> Processes();
    IGuardianProcess OpenProcess(int id);
    bool SetEfficiency(int id, bool enabled);
    bool SetCpuSets(int id, IReadOnlyList<uint> ids);
    double? MemoryUsedPercent();
    MemoryStats ReadMemoryLists();
    double? ReadVramPercent();
    bool PurgeStandby();
    bool HasNovaisPlan();
    Guid? ActivePlan();
    bool ActivatePlan(Guid id);
    int PauseWifi(IActionLog log);
    void ResumeWifi(IActionLog log);
    void Notify(string message, IActionLog log);
}

internal sealed class WindowsGuardianRuntime(GuardianEnvironment environment) : IGuardianRuntime
{
    public bool OnBattery => environment.OnBattery;
    public PowerSource PowerSource => environment.PowerSource;
    public IReadOnlyList<uint> BackgroundSets() => environment.Topology?.BackgroundSets() ?? [];
    public IReadOnlyList<uint> GameSets() => environment.Topology?.GameSets() ?? [];
    public bool DualCcdX3d => environment.DualCcdX3d;
    public bool CanUseDesktopPlan => environment.CanUseDesktopPlan;
    public IEnumerable<IGuardianProcess> Processes() => Process.GetProcesses().Select(process => new WindowsProcess(process));
    public IGuardianProcess OpenProcess(int id) => new WindowsProcess(Process.GetProcessById(id));
    public bool SetEfficiency(int id, bool enabled) => ProcessControl.SetEfficiencyMode(id, enabled);
    public bool SetCpuSets(int id, IReadOnlyList<uint> ids) => ProcessControl.SetCpuSets(id, ids);
    public double? MemoryUsedPercent() => NativeMemory.ReadUsage().UsedPercent;
    public MemoryStats ReadMemoryLists() => NativeMemory.ReadLists();
    public double? ReadVramPercent() => GuardianEnvironment.ReadVramPercent();
    public bool PurgeStandby() => ProcessControl.PurgeStandbyList();
    public bool HasNovaisPlan() => PowerPlans.NovaisPlanInstalled();
    public Guid? ActivePlan() => PowerPlans.Active();
    public bool ActivatePlan(Guid id) => PowerPlans.Activate(id);
    public int PauseWifi(IActionLog log) => WifiScan.Windows.Pause(log);
    public void ResumeWifi(IActionLog log) => WifiScan.Windows.Resume(log);
    public void Notify(string message, IActionLog log) => Notifier.Show("NOVAIS boost · Guardian", message, log);

    private sealed class WindowsProcess(Process process) : IGuardianProcess
    {
        public int Id => process.Id;
        public string Name => process.ProcessName;
        public ProcessPriorityClass Priority { get => process.PriorityClass; set => process.PriorityClass = value; }
        public TimeSpan CpuTime => process.TotalProcessorTime;
        public long WorkingSetBytes => process.WorkingSet64;
        public void Dispose() => process.Dispose();
    }
}

/// <summary>What the Guardian reads about this PC once: CPU topology and whether it is a dual-CCD X3D.</summary>
internal sealed class GuardianEnvironment
{
    private readonly Lazy<bool> _canUseDesktopPlan;
    private readonly Func<PowerSource> _powerSource;

    public GuardianEnvironment(FormFactorPreference preference = FormFactorPreference.Auto, IActionLog? log = null)
    {
        Topology = CpuTopologyReader.TryRead();
        _powerSource = FormFactorProbe.ReadPowerSource;
        DualCcdX3d = Topology is null || Topology.RequiresBalancedPowerPlan;
        _canUseDesktopPlan = new(() => FormFactorProbe.Detect(preference, log ?? new NullLog()).Value == FormFactor.Desktop);
    }

    public CpuTopology? Topology { get; }
    public bool DualCcdX3d { get; }
    public PowerSource PowerSource => _powerSource();
    public bool OnBattery => PowerSource == NovaisBoost.Core.PowerSource.Battery;
    public bool CanUseDesktopPlan => _canUseDesktopPlan.Value;

    /// <summary>Highest VRAM use across NVIDIA GPUs (NVML); null without an NVIDIA driver.</summary>
    public static double? ReadVramPercent() => Nvml.ReadMemory().Values.Select(memory => (double?)memory.UsedPercent).Max();
}

/// <summary>Wakes the idle Guardian when any process starts (Win32_ProcessStartTrace, needs administrator).</summary>
internal sealed class ProcessStartEvents : IDisposable
{
    private readonly ManagementEventWatcher _watcher;

    private ProcessStartEvents(ManagementEventWatcher watcher)
    {
        _watcher = watcher;
        _watcher.EventArrived += (_, args) =>
        {
            args.NewEvent.Dispose();
            Signal.Set();
        };
        _watcher.Start();
    }

    public ManualResetEvent Signal { get; } = new(false);

    public static ProcessStartEvents? TryCreate(IActionLog log)
    {
        try
        {
            return new ProcessStartEvents(new ManagementEventWatcher(new WqlEventQuery("SELECT ProcessName FROM Win32_ProcessStartTrace")));
        }
        catch (Exception error) when (error is ManagementException or UnauthorizedAccessException or COMException)
        {
            log.Warning($"Guardian: eventos de processo indisponíveis ({error.Message}); usando verificação periódica.");
            return null;
        }
    }

    public void Dispose()
    {
        try
        {
            _watcher.Stop();
        }
        catch (ManagementException)
        {
            // Already stopped.
        }
        _watcher.Dispose();
        Signal.Dispose();
    }
}

/// <summary>Per-process controls used by the Guardian. Every change is undone by the same functions.</summary>
internal static class ProcessControl
{
    private const uint ProcessSetInformation = 0x0200, ProcessSetLimitedInformation = 0x2000, ProcessQueryLimitedInformation = 0x1000;
    private const int ProcessPowerThrottling = 4;
    private const uint ThrottleExecutionSpeed = 0x1;

    /// <summary>17.2: Windows efficiency mode (EcoQoS). false = back to "let Windows decide".</summary>
    public static bool SetEfficiencyMode(int processId, bool enabled)
    {
        using var handle = OpenProcess(ProcessSetInformation, false, processId);
        if (handle.IsInvalid)
            return false;
        var state = new PowerThrottlingState { Version = 1, ControlMask = enabled ? ThrottleExecutionSpeed : 0, StateMask = enabled ? ThrottleExecutionSpeed : 0 };
        return SetProcessInformation(handle, ProcessPowerThrottling, ref state, Marshal.SizeOf<PowerThrottlingState>());
    }

    /// <summary>17.3/17.4: default CPU sets of a process; an empty list removes the restriction.</summary>
    public static bool SetCpuSets(int processId, IReadOnlyList<uint> cpuSets)
    {
        using var handle = OpenProcess(ProcessSetLimitedInformation | ProcessQueryLimitedInformation, false, processId);
        if (handle.IsInvalid)
            return false;
        return cpuSets.Count == 0 ? SetProcessDefaultCpuSets(handle, null, 0) : SetProcessDefaultCpuSets(handle, cpuSets.ToArray(), (uint)cpuSets.Count);
    }

    /// <summary>17.6: NtSetSystemInformation(SystemMemoryListInformation, MemoryPurgeStandbyList).</summary>
    public static bool PurgeStandbyList()
    {
        if (!Privileges.Enable(NativeMemory.ProfilePrivilege))
            return false;
        var command = 4; // MemoryPurgeStandbyList
        return NtSetSystemInformation(80, ref command, sizeof(int)) == 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PowerThrottlingState
    {
        public uint Version, ControlMask, StateMask;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern Microsoft.Win32.SafeHandles.SafeProcessHandle OpenProcess(uint access, bool inherit, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetProcessInformation(Microsoft.Win32.SafeHandles.SafeProcessHandle process, int informationClass,
        ref PowerThrottlingState information, int size);

    [DllImport("kernel32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool SetProcessDefaultCpuSets(Microsoft.Win32.SafeHandles.SafeProcessHandle process, uint[]? cpuSetIds, uint count);

    [DllImport("ntdll.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int NtSetSystemInformation(int informationClass, ref int information, int length);
}

/// <summary>Enables a privilege the elevated token already has (disabled by default).</summary>
internal static class Privileges
{
    public static bool Enable(string name)
    {
        using var process = Process.GetCurrentProcess();
        if (!OpenProcessToken(process.Handle, 0x28, out var token)) // ADJUST_PRIVILEGES | QUERY
            return false;
        try
        {
            if (!LookupPrivilegeValue(null, name, out var luid))
                return false;
            var state = new TokenPrivileges { Count = 1, Luid = luid, Attributes = 2 }; // SE_PRIVILEGE_ENABLED
            return AdjustTokenPrivileges(token, false, ref state, 0, IntPtr.Zero, IntPtr.Zero) && Marshal.GetLastWin32Error() == 0;
        }
        finally
        {
            CloseHandle(token);
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    private struct TokenPrivileges
    {
        public uint Count;
        public long Luid;
        public uint Attributes;
    }

    [DllImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

    [DllImport("advapi32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool LookupPrivilegeValue(string? system, string name, out long luid);

    [DllImport("advapi32.dll", SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool AdjustTokenPrivileges(IntPtr token, bool disableAll, ref TokenPrivileges state, int length, IntPtr previous, IntPtr returnLength);

    [DllImport("kernel32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool CloseHandle(IntPtr handle);
}

/// <summary>Active power plan (powercfg) for the "plan only during the game" option.</summary>
internal static partial class PowerPlans
{
    public static readonly Guid Novais = new("4e6f7661-6973-426f-6f73-740000000001");

    public static Guid? Active() => GuidPattern().Match(WindowsCommand.Run("powercfg.exe", "/getactivescheme")) is { Success: true } match
        ? Guid.Parse(match.Value) : null;

    public static bool NovaisPlanInstalled() => WindowsCommand.Run("powercfg.exe", "/list").Contains(Novais.ToString("D"), StringComparison.OrdinalIgnoreCase);

    public static bool Activate(Guid plan)
    {
        try
        {
            WindowsCommand.Run("powercfg.exe", "/setactive", plan.ToString("D"));
            return true;
        }
        catch (System.ComponentModel.Win32Exception)
        {
            return false;
        }
    }

    [GeneratedRegex(@"[0-9a-fA-F]{8}(-[0-9a-fA-F]{4}){3}-[0-9a-fA-F]{12}")]
    private static partial Regex GuidPattern();
}

/// <summary>17.7: Defender folder exclusions through MSFT_MpPreference (needs administrator; Tamper Protection may block).</summary>
internal sealed class WindowsDefenderExclusions : IDefenderExclusions
{
    private const string Scope = @"root\Microsoft\Windows\Defender";

    public bool Contains(string path) => Wmi.Query("SELECT ExclusionPath FROM MSFT_MpPreference", item => item["ExclusionPath"] as string[] ?? [], Scope)
        .SelectMany(paths => paths).Any(existing => string.Equals(existing.TrimEnd('\\'), path.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase));

    public void Set(string path, bool excluded)
    {
        using var preference = new ManagementClass(Scope, "MSFT_MpPreference", null);
        using var parameters = preference.GetMethodParameters(excluded ? "Add" : "Remove");
        parameters["ExclusionPath"] = new[] { path };
        using var result = preference.InvokeMethod(excluded ? "Add" : "Remove", parameters, null);
        var code = Convert.ToUInt32(result?["ReturnValue"] ?? 0u, CultureInfo.InvariantCulture);
        if (code != 0)
            throw new InvalidOperationException($"O Defender recusou a exclusão (código 0x{code:X8}). Se a Proteção contra Adulteração " +
                "estiver ligada, adicione a exclusão em Segurança do Windows > Proteção contra vírus e ameaças > Exclusões.");
    }
}
