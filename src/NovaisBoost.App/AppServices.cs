using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App;

internal sealed record AppRuntime(
    IHardwareProbe Probe, TweakEngine Engine, IReadOnlyList<TweakDefinition> Catalog,
    Func<IReadOnlyList<InstalledGame>> DetectGames, Func<IReadOnlyList<TweakDefinition>> DetectDynamicTweaks,
    IBootProtectionSystem? BootProtection = null, INetworkDiagnostics? NetworkDiagnostics = null,
    IGuardianRuntime? GuardianRuntime = null, IMaintenanceSystem? MaintenanceSystem = null, IViewTools? ViewTools = null,
    IUpdateSystem? UpdateSystem = null, IUninstallSystem? UninstallSystem = null, IBenchmarkCaptureSystem? BenchmarkCapture = null,
    IManagedPcSource? ManagedPcSource = null, IWifiReader? WifiReader = null, IUsbTopology? UsbTopology = null,
    IInputSettings? InputSettings = null, IUpdateFileSystem? UpdateFileSystem = null, Func<HardwareCardData>? ReadHardwareCard = null);

/// <summary>Everything a screen or scheduled task needs, created once per run. Expensive data is loaded lazily.</summary>
internal sealed class AppServices
{
    private HardwareSnapshot? _pc;
    private HardwareCoverage? _hardwareCoverage;
    private ManagedPc? _managedPc;
    private IReadOnlyList<InstalledGame>? _games;
    private IReadOnlyList<TweakDefinition>? _dynamic;
    private IReadOnlyList<HardwareProfile>? _profiles;
    private LocalEvidence? _evidence;
    private IReadOnlyList<TweakDefinition>? _repairs;
    private bool _cpuTopologyLoaded;
    private CpuTopology? _cpuTopology;
    private readonly Func<CpuTopology?> _cpuTopologyReader;
    private readonly AppRuntime _runtime;
    private TelemetrySession? _measurements;

    internal AppServices(string dataDirectory, IActionLog log, string owner, SnapshotManager snapshots, Func<AppServices, AppRuntime> runtime,
        Func<CpuTopology?>? cpuTopologyReader = null)
    {
        DataDirectory = dataDirectory;
        Log = log;
        Owner = owner;
        Snapshots = snapshots;
        _cpuTopologyReader = cpuTopologyReader ?? CpuTopologyReader.TryRead;
        _runtime = runtime(this);
    }

    private AppRuntime CreateWindowsRuntime(string? userSid, string? hardwareSettingsDirectory)
    {
        FormFactorPreference Preference() => AppSettings.Load(hardwareSettingsDirectory ?? DataDirectory, Log).PcOrDefault.FormFactor;
        var probe = new WindowsHardwareProbe(Log, () => Games, Preference,
            () => RepairView.Scan(this, TimeSpan.FromMilliseconds(900)));
        var packageSystem = OperatingSystem.IsWindows()
            ? (IStorePackageSystem)new WindowsStorePackageSystem()
            : new UnsupportedStorePackageSystem();
        var appx = new WindowsAppxPackages(Log, packageSystem);
        var nvidia = new NvidiaDrs();
        var repairCommands = WindowsRepairCommandSystem.Instance;
        var services = new WindowsServiceController(WindowsServiceStartupSystem.Instance);
        var engine = new TweakEngine(new WindowsRegistry(userSid), services, new WindowsPowerConfig(), Snapshots, Log,
            new WindowsScheduledTasks(Log), new WindowsPowerPlans(), compat => Compatibility.Check(compat, Pc, CpuTopology),
            nvidia, new WindowsDnsSettings(), new WindowsBcdStore(repairCommands), new WindowsPagefile(), new WindowsTcpSettings(repairCommands),
            new WindowsConfigFiles(),
            nvidia, Amd, new WindowsDefenderExclusions(), appx, new WindowsSystemFeatures(WindowsSystemFeatureCommands.Instance),
            new WindowsDirectXSettings(userSid), new WindowsDevices(),
            tweak => ManagedPc.BlockReason ?? (tweak.Level == TweakLevel.Safe ? null : HardwareCoverage.BlockReason(tweak.Level)),
            displayModes: new WindowsDisplayModes(DisplayModeConfirmation.Confirm, Log),
            shaderCaches: new WindowsShaderCaches(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)));
        return new(probe, engine, TweakCatalog.LoadEmbedded(), () => GameLibrary.Detect(DataCatalog.Games(), Log), () =>
            [.. new DeviceTweaks(Log).Generate(Games, Pc), .. DebloatTweaks.Generate(Log, appx, services)],
            ManagedPcSource: WindowsManagedPcSource.Instance, ReadHardwareCard: () => HardwareCard.Read(Log, Preference()));
    }

    public string DataDirectory { get; }
    public AmdAdlx Amd { get; } = new();
    public IActionLog Log { get; }
    public SnapshotManager Snapshots { get; }
    public IHardwareProbe Probe => _runtime.Probe;
    public TweakEngine Engine => _runtime.Engine;
    public IBootProtectionSystem BootSystem => _runtime.BootProtection ?? WindowsBootProtectionSystem.Instance;
    public INetworkDiagnostics Network => _runtime.NetworkDiagnostics ?? WindowsNetworkDiagnostics.Instance;
    public IMaintenanceSystem Maintenance => _runtime.MaintenanceSystem ?? WindowsMaintenanceSystem.Instance;
    public IViewTools ViewTools => _runtime.ViewTools ?? WindowsViewTools.Instance;
    public Updater Updater => new(_runtime.UpdateSystem ?? WindowsUpdateSystem.Instance,
        Updates.ResolveManifestUrl(Settings.UpdatesOrDefault), _runtime.UpdateFileSystem);
    internal IUsbTopology UsbTopology => _runtime.UsbTopology ?? WindowsUsbTopology.Instance;
    internal IInputSettings InputSettings => _runtime.InputSettings ?? WindowsInputSettings.Instance;
    public IUninstallSystem UninstallSystem => _runtime.UninstallSystem ?? WindowsUninstallSystem.Instance;
    public IWifiReader WifiReader => _runtime.WifiReader ?? WindowsWifiReader.Instance;
    public IBenchmarkCaptureSystem BenchmarkCapture => _runtime.BenchmarkCapture ?? WindowsBenchmarkCapture.Instance;
    public IReadOnlyList<TweakDefinition> StaticTweaks => _runtime.Catalog;
    public TelemetrySession Measurements => _measurements ??= new(MetricCatalog.LoadEmbedded(), DateTimeOffset.UnixEpoch, capacity: 60);

    /// <param name="userSid">Boot protection only: running as SYSTEM, map "HKCU" to this account's hive.</param>
    public static AppServices Create(string dataDirectory, IActionLog log, string owner, string? userSid = null, string? hardwareSettingsDirectory = null) =>
        new(dataDirectory, log, owner, new SnapshotManager(dataDirectory, owner, new WindowsRestorePoints(), log),
            app => app.CreateWindowsRuntime(userSid, hardwareSettingsDirectory));

    public string Owner { get; }

    public HardwareSnapshot Pc => _pc ??= CaptureAndRecord();
    public HardwareCardData HardwareSummary() => _pc is { } pc ? HardwareCardData.FromSnapshot(pc)
        : _runtime.ReadHardwareCard?.Invoke() ?? HardwareCardData.FromSnapshot(Pc);
    public HardwareCoverage HardwareCoverage => _hardwareCoverage ??= Pc.Coverage;

    /// <summary>F29.9: domain, Entra ID or MDM. A managed PC stays read-only (every tweak is blocked with the reason).</summary>
    public ManagedPc ManagedPc => _managedPc ??= _runtime.ManagedPcSource is { } source ? ManagedPcReader.Read(source, Log) : ManagedPc.NotManaged;

    public CpuTopology? CpuTopology
    {
        get
        {
            if (!_cpuTopologyLoaded)
            {
                _cpuTopology = _cpuTopologyReader();
                _cpuTopologyLoaded = true;
            }
            return _cpuTopology;
        }
    }

    private HardwareSnapshot CaptureAndRecord()
    {
        var pc = Probe.Capture();
        foreach (var sample in ExistingMetrics.Hardware(pc, System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString()))
            Measurements.Record(sample);
        return pc;
    }
    public IReadOnlyList<InstalledGame> Games => _games ??= _runtime.DetectGames();
    public IReadOnlyList<TweakDefinition> DynamicTweaks => _dynamic ??= _runtime.DetectDynamicTweaks();
    public IReadOnlyList<TweakDefinition> AllTweaks => [.. StaticTweaks, .. DynamicTweaks];

    /// <summary>Repair mode items (never part of AllTweaks or the levels).</summary>
    public IReadOnlyList<TweakDefinition> Repairs => _repairs ??= Core.Repairs.All(Environment.OSVersion.Version.Build.ToString(System.Globalization.CultureInfo.InvariantCulture));
    public IReadOnlyList<HardwareProfile> Profiles => _profiles ??= ProfileMatcher.Match(DataCatalog.Profiles(), Pc);

    private IReadOnlyDictionary<string, CommunityEvidence>? _community;
    private IReadOnlyList<CommunityClassSummary>? _communityClasses;

    /// <summary>F21: what similar PCs measured (only with the opt-in and an endpoint; read once per run, empty on any failure).</summary>
    public IReadOnlyDictionary<string, CommunityEvidence> CommunityEvidence => _community ??= CommunityClient.Query(this);
    public IReadOnlyList<CommunityClassSummary> CommunityClassEvidence => _communityClasses ??= CommunityClient.QueryClassEvidence(this);

    /// <summary>A/B test results measured on this PC (evidence.json).</summary>
    public LocalEvidence LocalEvidence => _evidence ??= LocalEvidence.Load(DataDirectory, Log);

    /// <summary>Tweak ids a matched hardware profile says must not run on this PC.</summary>
    public IReadOnlySet<string> AvoidedTweaks => Profiles.SelectMany(profile => profile.Avoid).ToHashSet(StringComparer.Ordinal);

    /// <summary>Forget cached detection (after a reboot-free change such as installing a game or applying tweaks).</summary>
    public void Refresh()
    {
        _pc = null;
        _hardwareCoverage = null;
        _managedPc = null;
        _games = null;
        _dynamic = null;
        _profiles = null;
        _evidence = null;
    }

    /// <summary>Read on every call so a change in settings.json takes effect the next time the Guardian starts.</summary>
    public AppSettings Settings => AppSettings.Load(DataDirectory, Log);

    public GuardianPolicy GuardianPolicy()
    {
        var games = DataCatalog.Games().Where(game => game.Id != "obs").ToArray();
        var settings = Settings.GuardianOrDefault;
        return new(new ProcessCatalog(DataCatalog.Processes()), games.SelectMany(game => game.Executables), settings.GamePriority, settings,
            games.Where(game => game.ProtectedByAntiCheat).SelectMany(game => game.Executables));
    }

    public GuardianService Guardian(bool echo) => new(GuardianPolicy(), Log, echo,
        _runtime.GuardianRuntime ?? new WindowsGuardianRuntime(new GuardianEnvironment(Settings.PcOrDefault.FormFactor, Log)),
        () => BetaReportQueue.ScheduleRetry(this, fromGuardian: true));
}
