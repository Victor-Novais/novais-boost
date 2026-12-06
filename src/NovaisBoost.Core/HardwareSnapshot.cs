namespace NovaisBoost.Core;

public interface IHardwareProbe
{
    HardwareSnapshot Capture();
}

public enum MemoryKind { Unknown, Ddr3, Ddr4, Ddr5 }
public enum DiskMedia { Unknown, Hdd, Ssd }
public enum DiskHealth { Unknown, Healthy, Warning, Unhealthy }
public enum GpuVendor { Other, Nvidia, Amd, Intel }
public enum DisplayConnection { Unknown, Hdmi, DisplayPort, Dvi, Internal, Other }

public sealed record HardwareSnapshot(
    DateTimeOffset CapturedAt,
    OsInfo Os,
    CpuInfo? Cpu,
    IReadOnlyList<GpuInfo> Gpus,
    MemoryInfo? Memory,
    BoardInfo? Board,
    IReadOnlyList<DiskInfo> Disks,
    IReadOnlyList<VolumeInfo> Volumes,
    IReadOnlyList<DisplayInfo> Displays,
    IReadOnlyList<NetworkInfo> Networks,
    PowerPlanInfo? PowerPlan,
    SystemFlags Flags,
    IReadOnlyList<ProcessUsage> TopProcesses,
    IReadOnlyList<string> ProbeErrors,
    DeepInfo? Deep = null,
    IReadOnlyList<DataSource>? Sources = null)
{
    public HardwareCoverage Coverage => HardwareCoverage.For(this);
}

/// <summary>Where a piece of the snapshot came from (WMI class, registry key, event log...), saved in the JSON report.</summary>
public sealed record DataSource(string Area, string Source);

/// <summary>Data for the deep diagnosis (F13). Null fields could not be read (no permission, no driver, old Windows).</summary>
/// <param name="TrimEnabled">From "fsutil behavior query DisableDeleteNotify" (NTFS). Needs administrator.</param>
/// <param name="WindowedVrr">The Windows "Variable refresh rate" graphics setting (VRROptimizeEnable); null when never set.</param>
/// <param name="Overlays">Overlay programs running now (names from <see cref="KnownSoftware.Overlays"/>).</param>
/// <param name="Optimizers">Other PC optimizers installed or running (names from data/optimizers.json).</param>
public sealed record DeepInfo(
    SystemEvents? Events = null,
    uint? MicrocodeRevision = null,
    PagefileInfo? Pagefile = null,
    bool? TrimEnabled = null,
    bool? WindowedVrr = null,
    IReadOnlyList<GameInstall>? Games = null,
    IReadOnlyList<string>? Overlays = null,
    IReadOnlyList<string>? Optimizers = null,
    IReadOnlyList<DiskReliability>? Reliability = null,
    IReadOnlyList<NicTuning>? Nics = null,
    IReadOnlyList<InterruptAffinity>? Affinity = null,
    IReadOnlyList<UsbDevice>? Usb = null,
    string? BypassIo = null,
    IReadOnlyList<OptimizerTrace>? OptimizerTraces = null,
    SystemDiagnostics? System = null,
    StorageDiagnostics? Storage = null,
    NotebookDiagnostics? Notebook = null,
    AudioFormatReport? Audio = null,
    bool StreamingSoftwareRunning = false);

/// <summary>Read-only system health facts collected from documented Windows providers.</summary>
public sealed record SystemDiagnostics(
    double? BootDurationMs = null,
    int? ServiceCount = null,
    int? ServiceStartupMismatches = null,
    int? ThirdPartyScheduledTaskCount = null,
    int? EnabledThirdPartyScheduledTaskCount = null,
    bool? VbsRunning = null,
    bool? HypervisorPresent = null,
    int? FirewallEnabledProfiles = null,
    int? FirewallProfiles = null,
    bool? UpdatesPending = null,
    bool? RestartPending = null,
    int? DevicesWithErrors = null,
    IReadOnlyList<DeviceHealth>? DeviceHealth = null,
    double? TimerResolutionMs = null,
    IReadOnlyList<MsiDeviceSupport>? MsiDevices = null,
    uint? CoreParkingMinCoresAc = null,
    uint? CoreParkingMinCoresDc = null,
    int? EcoQosProcesses = null,
    int? EcoQosProcessesReadable = null);

/// <summary>MSI support bit from the device's PnP registry key; it does not prove the active interrupt mode.</summary>
public sealed record MsiDeviceSupport(string Name, bool? Supported);

public sealed record DeviceHealth(string Name, string? DeviceId, uint ErrorCode, string? ErrorDescription);

public sealed record StorageDiagnostics(IReadOnlyList<StorageDeviceHealth> Devices);

public sealed record StorageDeviceHealth(string Name, PcieLink? Pcie, string? Driver);

/// <summary>MSFT_StorageReliabilityCounter of one physical disk (F19). Null fields: not reported by the drive.</summary>
/// <param name="Wear">Percentage of the rated endurance already used (NVMe "Percentage Used").</param>
public sealed record DiskReliability(string Name, int? TemperatureC, int? TemperatureMaxC, int? Wear, long? ReadErrorsUncorrected,
    long? PowerOnHours, bool? WriteCacheEnabled = null);

/// <summary>Receive Side Scaling and receive buffers of a physical network adapter (advanced properties, F19).</summary>
public sealed record NicTuning(string Name, bool? RssEnabled, int? ReceiveBuffers);

/// <summary>A device with an interrupt affinity policy set in its registry ("Interrupt Management\Affinity Policy").</summary>
/// <param name="Policy">DevicePolicy (0 = Windows default ... 4 = specified processors).</param>
/// <param name="Mask">AssignmentSetOverride as a processor mask; null when not set.</param>
public sealed record InterruptAffinity(string Device, int Policy, ulong? Mask);

public enum UsbDeviceKind { Mouse, Keyboard, Audio, Camera, Capture, Other }

/// <summary>A USB device and the host controller it hangs from (walking the device tree up to the PCI controller).</summary>
public sealed record UsbDevice(string Name, UsbDeviceKind Kind, string Controller);

/// <summary>Event log counts over the last <see cref="Days"/> days.</summary>
/// <param name="WheaFatal">WHEA-Logger 18: fatal hardware error (machine check).</param>
/// <param name="WheaCorrected">WHEA-Logger 17, 19, 47: corrected PCIe, CPU and memory errors.</param>
/// <param name="BugChecks">WER-SystemErrorReporting 1001: blue screens.</param>
/// <param name="UnexpectedShutdowns">Kernel-Power 41: reboots without a clean shutdown (includes blue screens).</param>
/// <param name="Minidumps">Files in %SystemRoot%\Minidump from the same period; null without administrator.</param>
/// <param name="DisplayResets">Display 4101 (TDR: the video driver stopped responding and recovered).</param>
/// <param name="NvidiaDriverErrors">nvlddmkm 13, 14 and 153.</param>
/// <param name="LiveKernelReports">Recent dump files in the default or configured WER live-report directory; null if inaccessible or unsupported.</param>
/// <param name="GameCrashEvents">Application Error 1000 and Application Hang 1002 events mapped to detected game executables; null if the Application log could not be read.</param>
/// <param name="VideoLiveKernelReports">Recent .dmp files named WATCHDOG or found under a WATCHDOG component folder; null when inventory is unavailable.</param>
public sealed record SystemEvents(int Days, int WheaFatal, int WheaCorrected, int BugChecks, int UnexpectedShutdowns,
    int? Minidumps, int DisplayResets, int NvidiaDriverErrors, int? LiveKernelReports = null,
    IReadOnlyList<GameCrashEvent>? GameCrashEvents = null, int? VideoLiveKernelReports = null);

/// <summary>A Windows Application Error or Application Hang event mapped to its executable.</summary>
public sealed record GameCrashEvent(DateTimeOffset Timestamp, string? ExecutablePath, string? ExecutableName, int EventId);

public sealed record GameCrashSummary(string GameName, string ExecutablePath, int Count, DateTimeOffset Latest);

/// <param name="Automatic">Win32_ComputerSystem.AutomaticManagedPagefile.</param>
/// <param name="Files">Paging files in use (Win32_PageFileUsage).</param>
public sealed record PagefileInfo(bool Automatic, IReadOnlyList<PagefileUsage> Files);

public sealed record PagefileUsage(string Path, long AllocatedMb);

/// <param name="Media">Media of the disk that holds the game folder.</param>
public sealed record GameInstall(string Name, string Path, DiskMedia Media, bool Nvme = false);

/// <summary>PCIe link of a device. Speed is the generation (1 = 2.5 GT/s ... 5 = 32 GT/s).</summary>
public sealed record PcieLink(int CurrentWidth, int MaxWidth, int CurrentGeneration, int MaxGeneration);

/// <summary>Instant reading from NVML (NVIDIA driver). ClocksEventReasons is the NVML bit mask.</summary>
public sealed record GpuSensors(int TemperatureC, int UtilizationPercent, ulong ClocksEventReasons,
    ulong? VramUsedBytes = null, bool HasTemperature = true, bool HasUtilization = true, bool HasClockReasons = true)
{
    public uint? GraphicsClockMhz { get; init; }
    public uint? SmClockMhz { get; init; }
    public uint? MemoryClockMhz { get; init; }
    public double? PowerWatts { get; init; }
    public double? PowerLimitWatts { get; init; }
    public int? MemoryControllerPercent { get; init; }
    public uint? MemoryBusWidthBits { get; init; }

    /// <summary>
    /// GP-15 estimate: bus width × NVML memory clock × 2 transfers per clock × controller load. NVML reports GDDR6 and GDDR6X
    /// at half the data rate (RTX 4070: 192 bits × 10 501 MHz × 2 = 504 GB/s, the published figure).
    /// </summary>
    public double? MemoryBandwidthBytesPerSecond => MemoryBusWidthBits is { } bits && MemoryClockMhz is { } mhz && MemoryControllerPercent is { } load
        ? bits / 8d * mhz * 1_000_000 * 2 * load / 100 : null;

    public const ulong SwPowerCap = 0x4, HwSlowdown = 0x8, SwThermalSlowdown = 0x20, HwThermalSlowdown = 0x40, HwPowerBrakeSlowdown = 0x80;

    public bool ThermalLimited => (ClocksEventReasons & (SwThermalSlowdown | HwThermalSlowdown | HwSlowdown)) != 0;
    public bool PowerLimited => (ClocksEventReasons & (SwPowerCap | HwPowerBrakeSlowdown)) != 0;
}

[method: System.Text.Json.Serialization.JsonConstructor]
public sealed record OsInfo(string Caption, string Build, string? DisplayVersion, TimeSpan Uptime, FormFactor FormFactor, bool OnBattery,
    string? FormFactorSource = null, bool FormFactorOverrideIgnored = false)
{
    public OsInfo(string Caption, string Build, string? DisplayVersion, TimeSpan Uptime, bool IsLaptop, bool OnBattery)
        : this(Caption, Build, DisplayVersion, Uptime, IsLaptop ? FormFactor.Laptop : FormFactor.Desktop, OnBattery) { }

    [System.Text.Json.Serialization.JsonIgnore]
    public bool IsLaptop
    {
        get => FormFactor == FormFactor.Laptop;
        init => FormFactor = value ? FormFactor.Laptop : FormFactor.Desktop;
    }

    [System.Text.Json.Serialization.JsonPropertyName("isLaptop")]
    public bool IsLaptopForJson => IsLaptop;
}

public sealed record CpuInfo(string Name, string Manufacturer, int Cores, int Threads, int MaxClockMhz)
{
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public CpuModelMatch? Classification => CpuCatalog.Embedded.Match(Name);
}

public sealed record GpuInfo(string Name, string? DriverVersion, DateOnly? DriverDate, long? VramBytes, bool? ResizableBar,
    PcieLink? Pcie = null, GpuSensors? Sensors = null, GpuPciId? PciId = null)
{
    private PcieLink? _pcie = Pcie;

    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public PcieLink? Pcie
    {
        get => IsDiscrete ? _pcie : null;
        init => _pcie = value;
    }

    public GpuVendor Vendor => PciId?.Vendor() ?? GpuClassifier.Vendor(Name);
    [System.Text.Json.Serialization.JsonIgnore(Condition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull)]
    public GpuModelMatch? Classification => GpuCatalog.Embedded.Match(PciId);

    public GpuKind Kind => PciId is not null ? Classification?.Kind ?? GpuKind.Unknown
        : GpuClassifier.IsIntegrated(Name) ? GpuKind.Integrated
        : Vendor != GpuVendor.Other ? GpuKind.Discrete
        : GpuKind.Unknown;
    public bool IsIntegrated => Kind == GpuKind.Integrated;
    public bool IsDiscrete => Kind == GpuKind.Discrete;
}

public sealed record MemoryInfo(long TotalBytes, long AvailableBytes, IReadOnlyList<MemoryModule> Modules, long NonPagedPoolBytes = 0,
    string? ModuleSource = null, bool UsageKnown = true)
{
    public double? UsedPercent => UsageKnown && TotalBytes > 0 ? 100d * (TotalBytes - AvailableBytes) / TotalBytes : null;
}

/// <param name="Slot">Win32_PhysicalMemory.DeviceLocator ("DIMM_A2", "ChannelA-DIMM1"...).</param>
/// <param name="Bank">Win32_PhysicalMemory.BankLabel ("BANK 0", "P0 CHANNEL A"...).</param>
public sealed record MemoryModule(
    string Slot, long CapacityBytes, int RatedMts, int ConfiguredMts, MemoryKind Kind, string? Manufacturer, string? PartNumber,
    string? Bank = null)
{
    public bool CanCheckProfile() => ConfiguredMts > 0 && (Kind != MemoryKind.Unknown || RatedMts > 0);

    /// <summary>SMBIOS type 17 Attributes bits 3:0 (SMBIOS 2.6+); null when the BIOS does not report it.</summary>
    public int? Ranks { get; init; }
}

public sealed record BoardInfo(string Manufacturer, string Product, string BiosVersion, DateOnly? BiosDate);

public sealed record DiskInfo(string Name, DiskMedia Media, string Bus, DiskHealth Health, long SizeBytes, bool IsSystem);

public sealed record VolumeInfo(string Letter, long TotalBytes, long FreeBytes, bool IsSystem, DiskMedia Media = DiskMedia.Unknown, bool Nvme = false)
{
    public double FreePercent => TotalBytes <= 0 ? 100 : 100d * FreeBytes / TotalBytes;
}

public sealed record DisplayInfo(string Name, int Width, int Height, int CurrentHz, int MaxHz,
    DisplayConnection Connection = DisplayConnection.Unknown)
{
    /// <summary>True only when a display or vendor source confirms Adaptive-Sync support; null when not read.</summary>
    public bool? AdaptiveSyncCapable { get; init; }
}

public sealed record NetworkInfo(string Name, bool Wired, bool Connected, long LinkBitsPerSecond);

public sealed record PowerPlanInfo(Guid Id, string Name)
{
    public static readonly Guid PowerSaver = new("a1841308-3668-4c4d-b0e4-6ad7290c1f1d");
    public static readonly Guid Balanced = new("381b4222-f694-41f0-9685-ff5bb260df2e");
    public static readonly Guid HighPerformance = new("8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c");
    public static readonly Guid UltimatePerformance = new("e9a42b02-d5df-448d-aa00-03f14749eb61");

    public bool IsWindowsDefault => Id == PowerSaver || Id == Balanced || Id == HighPerformance || Id == UltimatePerformance;
}

/// <summary>Windows settings relevant to gaming. Null means the value could not be read.</summary>
/// <param name="Antivirus">Products registered in Windows Security Center (root\SecurityCenter2), Microsoft Defender included.</param>
public sealed record SystemFlags(bool? GameMode, bool? HardwareGpuScheduling, bool? FastStartup, bool? MemoryIntegrity,
    IReadOnlyList<string>? Antivirus = null);

public sealed record ProcessUsage(string Name, int Instances, long WorkingSetBytes);

public static class GpuClassifier
{
    public static GpuVendor Vendor(string name) =>
        name.Contains("NVIDIA", StringComparison.OrdinalIgnoreCase) || name.Contains("GeForce", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Nvidia
        : name.Contains("AMD", StringComparison.OrdinalIgnoreCase) || name.Contains("Radeon", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Amd
        : name.Contains("Intel", StringComparison.OrdinalIgnoreCase) ? GpuVendor.Intel
        : GpuVendor.Other;

    /// <summary>Heuristic based on the driver name: integrated GPUs carry no model number.</summary>
    public static bool IsIntegrated(string name)
    {
        var text = name.Replace("(TM)", "", StringComparison.OrdinalIgnoreCase).Replace("(R)", "", StringComparison.OrdinalIgnoreCase);
        return Vendor(name) switch
        {
            GpuVendor.Amd => !System.Text.RegularExpressions.Regex.IsMatch(text, @"\b(RX|R[579]|Pro|FirePro|Instinct)\b", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            GpuVendor.Intel => !System.Text.RegularExpressions.Regex.IsMatch(text, @"\bArc\s+[AB]\d{3}", System.Text.RegularExpressions.RegexOptions.IgnoreCase),
            _ => false
        };
    }
}
