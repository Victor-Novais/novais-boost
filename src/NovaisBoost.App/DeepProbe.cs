using System.Diagnostics;
using System.Diagnostics.Eventing.Reader;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Microsoft.Win32;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.App;

/// <summary>Deep diagnosis collection (F13). Read-only, each item fails independently and is reported in ProbeErrors.</summary>
internal sealed partial class WindowsHardwareProbe
{
    private const int EventDays = 30;

    /// <summary>Where each area of the snapshot comes from; saved in the JSON report.</summary>
    private static readonly DataSource[] AreaSources =
    [
        new("Windows", "Win32_OperatingSystem, Win32_SystemEnclosure, Win32_Battery, GetSystemPowerStatus"),
        new("CPU", "Win32_Processor"),
        new("GPU", global::NovaisBoost.Core.Strings.T("legacy.4885a174fe36c474")),
        new(global::NovaisBoost.Core.Strings.T("legacy.3cc21982df542139"), "CM_Get_DevNode_Property: DEVPKEY_PciDevice_CurrentLinkWidth/MaxLinkWidth/CurrentLinkSpeed/MaxLinkSpeed"),
        new(global::NovaisBoost.Core.Strings.T("legacy.92f4f3ec7ed26969"), global::NovaisBoost.Core.Strings.T("legacy.97fdb36363ed0370")),
        new("RAM", "GetPerformanceInfo, SMBIOS tipo 17, Win32_PhysicalMemory como reserva"),
        new(global::NovaisBoost.Core.Strings.T("legacy.9d6b99cc168b0a1c"), "PowerDeterminePlatformRoleEx, SystemPowerCapabilities, Win32_SystemEnclosure.ChassisTypes"),
        new("Placa-mãe", "Win32_BaseBoard, Win32_BIOS"),
        new("Discos", @"root\Microsoft\Windows\Storage: MSFT_PhysicalDisk, MSFT_Partition"),
        new("Volumes", global::NovaisBoost.Core.Strings.T("legacy.7a692486ae864d98")),
        new("Monitores", global::NovaisBoost.Core.Strings.T("legacy.f1f2d8308cf21eb8")),
        new("Rede", @"root\StandardCimv2: MSFT_NetAdapter"),
        new("Energia", "powercfg /getactivescheme"),
        new("Configurações", @"Registro (GameBar, GraphicsDrivers, Session Manager\Power), Win32_DeviceGuard"),
        new("Eventos", global::NovaisBoost.Core.Strings.T("legacy.a642ca42c3387f88")),
        new("Microcódigo", @"HKLM\HARDWARE\DESCRIPTION\System\CentralProcessor\0 [Update Revision]"),
        new("Paginação", "Win32_ComputerSystem.AutomaticManagedPagefile, Win32_PageFileUsage"),
        new("TRIM", "fsutil behavior query DisableDeleteNotify"),
        new("VRR", @"HKCU\Software\Microsoft\DirectX\UserGpuPreferences [DirectXUserGlobalSettings]"),
        new("Jogos", global::NovaisBoost.Core.Strings.T("legacy.d9e4f8cecd663698")),
        new("Overlays e otimizadores", global::NovaisBoost.Core.Strings.T("legacy.e0bb052096276fdc")),
        new(global::NovaisBoost.Core.Strings.T("legacy.ce7111554fa4fd36"), global::NovaisBoost.Core.Strings.T("legacy.2945bd8d9b3e5f3d")),
        new(global::NovaisBoost.Core.Strings.T("legacy.dd5fd4fd889cb7a9"), global::NovaisBoost.Core.Strings.T("legacy.df06fe5a30a85daa")),
        new(global::NovaisBoost.Core.Strings.T("legacy.ce9ba19380d89b4e"), @"HKLM\SYSTEM\CurrentControlSet\Enum\...\Interrupt Management\Affinity Policy"),
        new("Controladores USB", global::NovaisBoost.Core.Strings.T("legacy.abae902cc1294669")),
        new("BypassIO", "fsutil bypassio state")
        ,new("Notebook", "Win32_Battery, Win32_ComputerSystem, MSAcpi_ThermalZoneTemperature, QueryDisplayConfig")
    ];

    private DeepInfo ReadDeep(IReadOnlyList<VolumeInfo> volumes, IReadOnlyList<GpuInfo> gpus)
    {
        var processes = Try("Processos", () => ProcessNames()) ?? [];
        var processCatalog = new ProcessCatalog(DataCatalog.Processes());
        var affinity = Try(global::NovaisBoost.Core.Strings.T("legacy.ce9ba19380d89b4e"), ReadAffinity);
        var traces = CollectOptimizerTraces(log, scanRepairs, processes, affinity ?? []);
        var games = Try("Jogos", () => ReadGames(volumes)) ?? [];
        return new DeepInfo(
            Try("Eventos", () => ReadEvents(games)),
            Try("Microcódigo", () => ReadMicrocode() is { } revision ? new StrongBoxed<uint>(revision) : null)?.Value,
            Try("Paginação", ReadPagefile),
            Try("TRIM", () => ReadTrim() is { } trim ? new StrongBoxed<bool>(trim) : null)?.Value,
            Try("VRR", () => ReadWindowedVrr() is { } vrr ? new StrongBoxed<bool>(vrr) : null)?.Value,
            games,
            KnownSoftware.MatchOverlays(processes),
            OptimizerNames(traces),
            Try(global::NovaisBoost.Core.Strings.T("legacy.6d5cf23f2b37e4bc"), ReadReliability),
            Try(global::NovaisBoost.Core.Strings.T("legacy.cc6f814f3891f251"), ReadNics),
            affinity,
            Try("Controladores USB", ReadUsb),
            Try("BypassIO", ReadBypassIo), traces,
            Try(global::NovaisBoost.Core.Strings.T("legacy.f550713fd199aecb"), ReadSystemDiagnostics),
            Try(global::NovaisBoost.Core.Strings.T("legacy.d724f8f886946776"), ReadStorageDiagnostics),
            Try("Notebook", () => ReadNotebook(gpus, processes)),
            Try("Áudio", () => new WasapiAudioDiagnostics(_audioProvider).Read()),
            processes.Any(name => processCatalog.Find(name)?.Category == ProcessCategory.Streaming));
    }

    private static NotebookDiagnostics ReadNotebook(IReadOnlyList<GpuInfo> gpus, IReadOnlyList<string> processes)
    {
        var battery = Wmi.Query("SELECT BatteryStatus, EstimatedChargeRemaining, EstimatedRunTime, DesignCapacity, FullChargeCapacity, CycleCount FROM Win32_Battery",
            item => WindowsBatteryTelemetryReader.MapHealth(name => item[name])).FirstOrDefault();
        var graphics = ReadHybridGraphics(gpus);
        var thermal = MaxThermalStatus(Wmi.Query("SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature",
            item => AcpiTemperatureCelsius(item["CurrentTemperature"]), @"root\wmi"));
        var computer = Wmi.Query("SELECT Manufacturer, Model, Product FROM Win32_ComputerSystem",
            item => (Manufacturer: (item["Manufacturer"] as string)?.Trim(), Product: ((item["Model"] as string) ?? (item["Product"] as string))?.Trim())).FirstOrDefault();
        var mode = DataCatalog.NotebookModes().FirstOrDefault(entry => computer.Manufacturer?.Contains(entry.Manufacturer, StringComparison.OrdinalIgnoreCase) == true);
        var advice = ManufacturerAdvice(mode, computer.Manufacturer, computer.Product, processes);
        return new NotebookDiagnostics(FormFactorProbe.ReadPowerSource(), battery, graphics, thermal, advice);
    }

    internal static double? AcpiTemperatureCelsius(object? value) => value is null
        ? null
        : Convert.ToDouble(value, CultureInfo.InvariantCulture) / 10 - 273.15;

    internal static ThermalStatus? MaxThermalStatus(IEnumerable<double?> temperatures)
    {
        var maximum = temperatures.Where(value => value is > 0 and < 150).DefaultIfEmpty().Max();
        return maximum > 0 ? new ThermalStatus(maximum, null, "MSAcpi_ThermalZoneTemperature") : null;
    }

    internal static ManufacturerModeAdvice? ManufacturerAdvice(NotebookModeDefinition? mode, string? manufacturer,
        string? product, IReadOnlyList<string> processes, string? language = null)
    {
        if (mode is null || manufacturer is null)
            return null;
        var running = processes.Any(name => mode.ProcessNames.Contains(name, StringComparer.OrdinalIgnoreCase));
        var useEnglish = (language ?? global::NovaisBoost.Core.Strings.Language) == global::NovaisBoost.Core.Strings.English;
        var recommendation = useEnglish
            ? mode.RecommendationEn ?? mode.Recommendation
            : mode.Recommendation;
        var source = useEnglish
            ? mode.SourceEn ?? mode.Source
            : mode.Source;
        return new ManufacturerModeAdvice(manufacturer, product,
            recommendation + (running ? global::NovaisBoost.Core.Strings.T("legacy.ade95c5ccb32de62") : global::NovaisBoost.Core.Strings.T("legacy.4ba2606f69888b45")),
            source);
    }

    private static HybridGraphicsInfo ReadHybridGraphics(IReadOnlyList<GpuInfo> gpus)
    {
        var hasIntegrated = gpus.Any(gpu => gpu.IsIntegrated);
        var hasDiscrete = gpus.Any(gpu => gpu.IsDiscrete);
        if (!hasIntegrated || !hasDiscrete)
            return ClassifyHybridGraphics(gpus, []);

        var paths = ReadDisplayConnections();
        var internalAdapters = new List<string>();
        for (uint index = 0; ; index++)
        {
            var adapter = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(null, index, ref adapter, 0))
                break;
            if (adapter.DeviceName is not { Length: > 0 } device || adapter.DeviceString is not { Length: > 0 } name ||
                !paths.TryGetValue(device, out var connection) || connection != DisplayConnection.Internal)
                continue;
            internalAdapters.Add(name);
        }

        return ClassifyHybridGraphics(gpus, internalAdapters);
    }

    internal static HybridGraphicsInfo ClassifyHybridGraphics(IReadOnlyList<GpuInfo> gpus, IReadOnlyList<string> internalAdapters)
    {
        var hasIntegrated = gpus.Any(gpu => gpu.IsIntegrated);
        var hasDiscrete = gpus.Any(gpu => gpu.IsDiscrete);
        if (!hasIntegrated || !hasDiscrete)
            return new HybridGraphicsInfo(hasIntegrated, hasDiscrete, InternalDisplayPath.Unknown, "Win32_VideoController");
        if (internalAdapters.Count == 0)
            return new HybridGraphicsInfo(true, true, InternalDisplayPath.Unknown, "QueryDisplayConfig", global::NovaisBoost.Core.Strings.T("legacy.f1b8c8ab1f63fbcc"));
        var discrete = gpus.Where(gpu => gpu.IsDiscrete).Select(gpu => gpu.Name).ToArray();
        var onDiscrete = internalAdapters.Any(adapter => discrete.Any(name => adapter.Contains(name, StringComparison.OrdinalIgnoreCase) || name.Contains(adapter, StringComparison.OrdinalIgnoreCase)));
        return new HybridGraphicsInfo(true, true, onDiscrete ? InternalDisplayPath.Discrete : InternalDisplayPath.Integrated, "QueryDisplayConfig + EnumDisplayDevices");
    }

    private sealed record StrongBoxed<T>(T Value) where T : struct;

    private static SystemDiagnostics ReadSystemDiagnostics()
    {
        var parking = ReadCoreParking();
        var ecoQos = ReadEcoQos();
        return new SystemDiagnostics(
            ReadBootDuration(),
            ReadServices(out var serviceMismatches, out var serviceCount) ? serviceCount : null,
            serviceMismatches,
            ReadThirdPartyTasks(out var enabledTasks),
            enabledTasks,
            ReadVbsRunning(),
            ReadHypervisorPresent(),
            ReadFirewall(out var firewallProfiles),
            firewallProfiles,
            ReadUpdatesPending(),
            ReadRestartPending(),
            ReadDeviceErrors(out var deviceHealth),
            deviceHealth,
            TimerResolutionMs: LatencyProbe.ReadTimerResolutionMs(),
            MsiDevices: ReadMsiDevicesSafe(),
            CoreParkingMinCoresAc: parking.Ac,
            CoreParkingMinCoresDc: parking.Dc,
            EcoQosProcesses: ecoQos.Enabled,
            EcoQosProcessesReadable: ecoQos.Readable);
    }

    private static IReadOnlyList<MsiDeviceSupport>? ReadMsiDevicesSafe()
    {
        try { return ReadMsiDevices(); }
        catch (Exception error) when (error is not OutOfMemoryException) { return null; }
    }

    private static (uint? Ac, uint? Dc) ReadCoreParking()
    {
        try
        {
            var power = new WindowsPowerSystem();
            var scheme = power.Active();
            var subgroup = new Guid("54533251-82be-4824-96c1-47b60b740d00");
            var setting = new Guid("0cc5b647-c1df-4637-891a-dec35c318583");
            var ac = power.Read(scheme, subgroup, setting, pluggedIn: true);
            var dc = power.Read(scheme, subgroup, setting, pluggedIn: false);
            return (ac.Error == 0 ? ac.Value : null, dc.Error == 0 ? dc.Value : null);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return (null, null);
        }
    }

    private static (int? Enabled, int? Readable) ReadEcoQos()
    {
        if (!OperatingSystem.IsWindowsVersionAtLeast(10, 0, 22000))
            return (null, null);

        Process[] processes;
        try
        {
            var all = Process.GetProcesses();
            processes = all.Take(1000).ToArray();
            foreach (var skipped in all.Skip(1000))
                skipped.Dispose();
        }
        catch (Exception error) when (error is not OutOfMemoryException) { return (null, null); }

        var enabled = 0;
        var readable = 0;
        try
        {
            foreach (var process in processes)
            {
                try
                {
                    var state = new ProcessPowerThrottlingState { Version = 1 };
                    if (!GetProcessInformation(process.Handle, 4, ref state, (uint)Marshal.SizeOf<ProcessPowerThrottlingState>()))
                        continue;
                    readable++;
                    if ((state.ControlMask & 1) != 0 && (state.StateMask & 1) != 0)
                        enabled++;
                }
                catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
                {
                    // Protected processes may deny a read-only query.
                }
            }
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
        return readable == 0 ? (null, 0) : (enabled, readable);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct ProcessPowerThrottlingState
    {
        public uint Version;
        public uint ControlMask;
        public uint StateMask;
    }

    [DllImport("kernel32.dll", ExactSpelling = true, SetLastError = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetProcessInformation(IntPtr process, int processInformationClass,
        ref ProcessPowerThrottlingState processInformation, uint processInformationSize);

    /// <summary>Event 100's BootDuration is an event-data field, not a registry value.</summary>
    internal static double? ParseBootDuration(string xml)
    {
        var match = Regex.Match(xml, "<Data\\s+Name=[\"']BootDuration[\"']\\s*>(?<value>\\d+)</Data>", RegexOptions.IgnoreCase);
        return match.Success && double.TryParse(match.Groups["value"].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value : null;
    }

    private static double? ReadBootDuration()
    {
        try
        {
            var query = new EventLogQuery("Microsoft-Windows-Diagnostics-Performance/Operational", PathType.LogName,
                "*[System[(EventID=100)]]") { ReverseDirection = true };
            using var reader = new EventLogReader(query);
            using var record = reader.ReadEvent();
            return record is null ? null : ParseBootDuration(record.ToXml());
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static bool ReadServices(out int mismatches, out int count)
    {
        mismatches = 0;
        count = 0;
        try
        {
            var expected = DataCatalog.CriticalServices().ToDictionary(service => service.Name, StringComparer.OrdinalIgnoreCase);
            var services = Wmi.Query("SELECT Name, StartMode, DelayedAutoStart FROM Win32_Service", item =>
                (Name: (string?)item["Name"] ?? "", Mode: (string?)item["StartMode"] ?? "", Delayed: item["DelayedAutoStart"] as bool?),
                timeout: TimeSpan.FromSeconds(4));
            count = services.Length;
            foreach (var service in services)
            {
                if (!expected.TryGetValue(service.Name, out var baseline))
                    continue;
                var actual = service.Mode switch
                {
                    "Auto" when service.Delayed == true => ServiceStartup.AutomaticDelayed,
                    "Auto" => ServiceStartup.Automatic,
                    "Manual" => ServiceStartup.Manual,
                    "Disabled" => ServiceStartup.Disabled,
                    _ => (ServiceStartup?)null
                };
                if (actual is null || actual != baseline.Startup)
                    mismatches++;
            }
            return true;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return false;
        }
    }

    private static int? ReadThirdPartyTasks(out int? enabled)
    {
        enabled = null;
        try
        {
            var csv = WindowsCommand.Run(TimeSpan.FromSeconds(4), "schtasks.exe", "/query", "/fo", "csv", "/v", "/nh");
            var rows = csv.Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
                .Select(ParseCsvRow).Where(row => row.Count > 1)
                .Where(row => row[0] is { Length: > 0 } name && !name.StartsWith("\\Microsoft\\Windows\\", StringComparison.OrdinalIgnoreCase))
                .ToArray();
            enabled = rows.Count(row => row.Any(cell => cell.Equals("Ready", StringComparison.OrdinalIgnoreCase)));
            return rows.Length;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    internal static IReadOnlyList<string> ParseCsvRow(string line)
    {
        var values = new List<string>();
        var value = new System.Text.StringBuilder();
        var quoted = false;
        for (var index = 0; index < line.Length; index++)
        {
            var character = line[index];
            if (character == '"' && quoted && index + 1 < line.Length && line[index + 1] == '"')
            {
                value.Append('"');
                index++;
            }
            else if (character == '"')
                quoted = !quoted;
            else if (character == ',' && !quoted)
            {
                values.Add(value.ToString().Trim());
                value.Clear();
            }
            else
                value.Append(character);
        }
        values.Add(value.ToString().Trim());
        return values;
    }

    private static bool? ReadVbsRunning()
    {
        try
        {
            return Wmi.Query("SELECT VirtualizationBasedSecurityStatus FROM Win32_DeviceGuard", item =>
                Convert.ToInt32(item["VirtualizationBasedSecurityStatus"] ?? 0, CultureInfo.InvariantCulture),
                @"root\Microsoft\Windows\DeviceGuard", TimeSpan.FromSeconds(3)).FirstOrDefault() == 2;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static bool? ReadHypervisorPresent()
    {
        try
        {
            return Wmi.Query("SELECT HypervisorPresent FROM Win32_ComputerSystem", item => item["HypervisorPresent"] as bool?,
                timeout: TimeSpan.FromSeconds(3)).FirstOrDefault();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static int? ReadFirewall(out int? profiles)
    {
        profiles = null;
        try
        {
            var values = Wmi.Query("SELECT Enabled FROM MSFT_NetFirewallProfile", item => item["Enabled"] as bool?,
                @"root\StandardCimv2", TimeSpan.FromSeconds(3)).Where(value => value.HasValue).Select(value => value!.Value).ToArray();
            profiles = values.Length;
            return values.Count(value => value);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static readonly CachedUpdateStatus Updates = new(SearchLocalUpdates, TimeSpan.FromSeconds(2));

    private static bool? ReadUpdatesPending() => Updates.Read();

    private static int? SearchLocalUpdates(bool online, bool allowServiceUpgrade)
    {
        object? session = null, searcher = null, result = null, updates = null;
        try
        {
            var type = Type.GetTypeFromProgID("Microsoft.Update.Session");
            if (type is null || (session = Activator.CreateInstance(type)) is null)
                return null;
            searcher = ((dynamic)session).CreateUpdateSearcher();
            ((dynamic)searcher).Online = online;
            ((dynamic)searcher).CanAutomaticallyUpgradeService = allowServiceUpgrade;
            result = ((dynamic)searcher).Search("IsInstalled=0 and IsHidden=0");
            updates = ((dynamic)result).Updates;
            return (int)((dynamic)updates).Count;
        }
        finally
        {
            foreach (var resource in new[] { updates, result, searcher, session })
                if (resource is not null && Marshal.IsComObject(resource))
                    Marshal.ReleaseComObject(resource);
        }
    }

    private static bool? ReadRestartPending()
    {
        static bool KeyExists(RegistryHive hive, string path)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = root.OpenSubKey(path);
            return key is not null;
        }

        static bool ValueExists(RegistryHive hive, string path, string valueName)
        {
            using var root = RegistryKey.OpenBaseKey(hive, RegistryView.Registry64);
            using var key = root.OpenSubKey(path);
            return key?.GetValue(valueName) is not null;
        }

        try
        {
            return KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\WindowsUpdate\Auto Update\RebootRequired") ||
                KeyExists(RegistryHive.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Component Based Servicing\RebootPending") ||
                ValueExists(RegistryHive.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager", "PendingFileRenameOperations");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    private static StorageDiagnostics ReadStorageDiagnostics()
    {
        var drivers = WindowsCommand.Run(TimeSpan.FromSeconds(3), "driverquery.exe", "/fo", "csv", "/nh")
            .Split(["\r\n", "\n"], StringSplitOptions.RemoveEmptyEntries)
            .Select(ParseCsvRow)
            .Where(row => row.Count > 0)
            .Select(row => row[0])
            .Where(name => name.Contains("stor", StringComparison.OrdinalIgnoreCase) || name.Contains("nvme", StringComparison.OrdinalIgnoreCase))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
        var deviceDrivers = Wmi.Query("SELECT DeviceID, Service FROM Win32_PnPSignedDriver", item =>
                (Id: (string?)item["DeviceID"] ?? "", Service: (string?)item["Service"]), timeout: TimeSpan.FromSeconds(4))
            .Where(item => item.Id.Length > 0)
            .ToDictionary(item => item.Id, item => item.Service, StringComparer.OrdinalIgnoreCase);
        var devices = Wmi.Query("SELECT Model, PNPDeviceID, InterfaceType FROM Win32_DiskDrive", item =>
            (Name: (string?)item["Model"] ?? "Disco", Id: (string?)item["PNPDeviceID"] ?? "", Interface: (string?)item["InterfaceType"] ?? ""),
            timeout: TimeSpan.FromSeconds(4))
            .Where(device => device.Interface.Equals("SCSI", StringComparison.OrdinalIgnoreCase) ||
                device.Name.Contains("NVMe", StringComparison.OrdinalIgnoreCase))
            .Select(device => new StorageDeviceHealth(device.Name,
                device.Id.StartsWith("PCI\\", StringComparison.OrdinalIgnoreCase) ? ReadPcieLink(device.Id) : null,
                deviceDrivers.GetValueOrDefault(device.Id) ?? drivers.FirstOrDefault()))
            .ToArray();
        return new StorageDiagnostics(devices);
    }

    private static int? ReadDeviceErrors(out IReadOnlyList<DeviceHealth>? devices)
    {
        devices = null;
        try
        {
            var rows = Wmi.Query("SELECT Name, PNPDeviceID, ConfigManagerErrorCode, Status, ErrorDescription FROM Win32_PnPEntity",
                item => new DeviceHealth((string?)item["Name"] ?? "?", item["PNPDeviceID"] as string,
                    Convert.ToUInt32(item["ConfigManagerErrorCode"] ?? 0u, CultureInfo.InvariantCulture), item["ErrorDescription"] as string),
                timeout: TimeSpan.FromSeconds(5)).Where(device => device.ErrorCode != 0).ToArray();
            devices = rows;
            return rows.Length;
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return null;
        }
    }

    internal static IReadOnlyList<string> OptimizerNames(IEnumerable<OptimizerTrace> traces) =>
        traces.Select(trace => trace.Optimizer).OfType<string>().Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

    internal static IReadOnlyList<OptimizerTrace> CollectOptimizerTraces(IActionLog log, Func<RepairScan>? repairs,
        IEnumerable<string>? processes = null, IReadOnlyList<InterruptAffinity>? affinity = null)
    {
        T[] Read<T>(string source, Func<IEnumerable<T>> read)
        {
            try { return read().ToArray(); }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Warning($"{source}: {error.Message}");
                return [];
            }
        }

        return OptimizerTraces.Collect(DataCatalog.Optimizers(), Read("Uninstall", InstalledPrograms),
            processes ?? Read("GetProcesses", ProcessNames), Read("powercfg /list", () =>
                WindowsCommand.Run(TimeSpan.FromMilliseconds(700), "powercfg.exe", "/list").Split('\n')
                    .Select(line => ParsePowerPlan(line.TrimEnd().TrimEnd('*'))).OfType<PowerPlanInfo>()),
            affinity ?? Read("Affinity Policy", () => Wmi.Within(ReadAffinity, TimeSpan.FromMilliseconds(500))),
            Read("Reparos", () => repairs?.Invoke().Found.Select(item => item.Repair) ?? []));
    }

    private static string[] ProcessNames()
    {
        var processes = Process.GetProcesses();
        try
        {
            return processes.Select(process => process.ProcessName).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        }
        finally
        {
            foreach (var process in processes)
                process.Dispose();
        }
    }

    // ------------------------------------------------------------------ event log (13.3, 13.4, 13.5)

    private SystemEvents ReadEvents(GameInstall[] games)
    {
        int Count(string provider, params int[] ids)
        {
            var filter = string.Join(" or ", ids.Select(id => $"EventID={id}"));
            var query = new EventLogQuery("System", PathType.LogName,
                $"*[System[Provider[@Name='{provider}'] and ({filter}) and TimeCreated[timediff(@SystemTime) <= {EventDays * 86_400_000L}]]]");
            using var reader = new EventLogReader(query);
            var count = 0;
            for (var record = reader.ReadEvent(); record is not null; record = reader.ReadEvent())
            {
                using (record)
                    count++;
            }
            return count;
        }

        int? minidumps = null;
        try
        {
            var folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Minidump");
            minidumps = Directory.Exists(folder)
                ? Directory.EnumerateFiles(folder, "*.dmp").Count(file => DateTime.Now - File.GetLastWriteTime(file) <= TimeSpan.FromDays(EventDays))
                : 0;
        }
        catch (UnauthorizedAccessException)
        {
            // Without administrator the folder is not readable; the event log still counts blue screens.
        }

        var now = DateTimeOffset.Now;
        GameCrashEvent[]? appEvents;
        if (games.Length == 0)
            appEvents = [];
        else
        {
            var allAppEvents = Try(global::NovaisBoost.Core.Strings.T("stability.gameCrash.area"), ReadApplicationCrashes);
            appEvents = allAppEvents is null ? null : GameCrashMatcher.ForGames(games, allAppEvents, now, EventDays).ToArray();
        }
        var liveReports = CountLiveKernelReports(now);
        return new SystemEvents(EventDays,
            WheaFatal: Count("Microsoft-Windows-WHEA-Logger", 18),
            WheaCorrected: Count("Microsoft-Windows-WHEA-Logger", 17, 19, 47),
            BugChecks: Count("Microsoft-Windows-WER-SystemErrorReporting", 1001),
            UnexpectedShutdowns: Count("Microsoft-Windows-Kernel-Power", 41),
            Minidumps: minidumps,
            DisplayResets: Count("Display", 4101),
            NvidiaDriverErrors: Count("nvlddmkm", 13, 14, 153),
            LiveKernelReports: liveReports.Total,
            GameCrashEvents: appEvents,
            VideoLiveKernelReports: liveReports.Video);
    }

    private static GameCrashEvent[] ReadApplicationCrashes()
    {
        var query = new EventLogQuery("Application", PathType.LogName,
            $"*[System[((Provider[@Name='Application Error'] and EventID=1000) or (Provider[@Name='Application Hang'] and EventID=1002)) and TimeCreated[timediff(@SystemTime) <= {EventDays * 86_400_000L}]]]");
        using var reader = new EventLogReader(query);
        var crashes = new List<GameCrashEvent>();
        for (var record = reader.ReadEvent(); record is not null; record = reader.ReadEvent())
        {
            using (record)
            {
                if (record.TimeCreated is not { } created)
                    continue;
                var timestamp = new DateTimeOffset(created).ToUniversalTime();
                if (ApplicationCrashEventParser.Parse(record.ToXml(), timestamp) is { } crash)
                    crashes.Add(crash);
            }
        }
        return crashes.ToArray();
    }

    private static LiveKernelReportCounts CountLiveKernelReports(DateTimeOffset now)
    {
        try
        {
            using var crashControl = Registry.LocalMachine.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\CrashControl");
            var windowsDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            var root = ResolveLiveKernelReportsPath(windowsDirectory, crashControl?.GetValue("LiveKernelReportsPath") as string);
            if (root is null)
                return new(null, null);
            if (!Directory.Exists(root))
                return new(0, 0);
            if ((File.GetAttributes(root) & FileAttributes.ReparsePoint) != 0)
                return new(null, null);

            var count = 0;
            var videoCount = 0;
            var pending = new Stack<string>();
            pending.Push(root);
            var cutoff = now.AddDays(-EventDays).UtcDateTime;
            var visitedFiles = 0;
            var visitedDirectories = 0;
            while (pending.Count > 0)
            {
                if (++visitedDirectories > 1000)
                    return new(null, null);
                var folder = pending.Pop();
                foreach (var file in Directory.EnumerateFiles(folder, "*.dmp", SearchOption.TopDirectoryOnly))
                {
                    if (++visitedFiles > 5000)
                        return new(null, null);
                    var fileAttributes = File.GetAttributes(file);
                    var lastWrite = File.GetLastWriteTimeUtc(file);
                    if ((fileAttributes & FileAttributes.ReparsePoint) == 0 && lastWrite >= cutoff && lastWrite <= now.AddMinutes(5).UtcDateTime)
                    {
                        count++;
                        if (IsVideoWatchdogDump(root, folder, file))
                            videoCount++;
                    }
                }
                foreach (var directory in Directory.EnumerateDirectories(folder, "*", SearchOption.TopDirectoryOnly))
                    if ((File.GetAttributes(directory) & FileAttributes.ReparsePoint) == 0)
                        pending.Push(directory);
            }
            return new(count, videoCount);
        }
        catch (Exception error) when (error is UnauthorizedAccessException or IOException or SecurityException or ArgumentException)
        {
            return new(null, null);
        }
    }

    private static bool IsVideoWatchdogDump(string root, string folder, string file)
    {
        var fileName = Path.GetFileName(file);
        if (fileName.StartsWith("WATCHDOG", StringComparison.OrdinalIgnoreCase) ||
            fileName.StartsWith("AMD_WATCHDOG", StringComparison.OrdinalIgnoreCase))
            return true;
        var relativeFolder = Path.GetRelativePath(root, folder);
        return relativeFolder.Split([Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar], StringSplitOptions.RemoveEmptyEntries)
            .Any(segment => segment.Equals("WATCHDOG", StringComparison.OrdinalIgnoreCase));
    }

    private sealed record LiveKernelReportCounts(int? Total, int? Video);

    internal static string? ResolveLiveKernelReportsPath(string windowsDirectory, string? redirectedPath)
    {
        if (string.IsNullOrWhiteSpace(redirectedPath))
            return Path.Combine(windowsDirectory, "LiveKernelReports");
        var path = Environment.ExpandEnvironmentVariables(redirectedPath.Trim()).Replace('/', '\\');
        if (path.StartsWith(@"\??\", StringComparison.Ordinal))
            path = path[4..];
        else if (path.StartsWith("??\\", StringComparison.Ordinal))
            path = path[3..];
        return Path.IsPathFullyQualified(path) && Regex.IsMatch(path, @"^[A-Za-z]:\\", RegexOptions.CultureInvariant)
            ? path
            : null;
    }

    // ------------------------------------------------------------------ microcode, paging file, TRIM, VRR

    /// <summary>Intel keeps the revision in the high DWORD of the 8-byte value; AMD in the low one.</summary>
    private static uint? ReadMicrocode()
    {
        using var key = Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\CentralProcessor\0");
        return key?.GetValue("Update Revision") switch
        {
            byte[] { Length: >= 8 } data when BitConverter.ToUInt32(data, 4) != 0 => BitConverter.ToUInt32(data, 4),
            byte[] { Length: >= 4 } data => BitConverter.ToUInt32(data, 0),
            _ => null
        };
    }

    private static PagefileInfo ReadPagefile()
    {
        var automatic = Wmi.Query("SELECT AutomaticManagedPagefile FROM Win32_ComputerSystem", item => item["AutomaticManagedPagefile"] is true).FirstOrDefault();
        var files = Wmi.Query("SELECT Name, AllocatedBaseSize FROM Win32_PageFileUsage",
            item => new PagefileUsage(((string?)item["Name"] ?? "?").Trim(), Convert.ToInt64(item["AllocatedBaseSize"] ?? 0L, CultureInfo.InvariantCulture)));
        return new PagefileInfo(automatic, files);
    }

    private static bool? ReadTrim()
    {
        var match = Regex.Match(WindowsCommand.Run("fsutil.exe", "behavior", "query", "DisableDeleteNotify"), @"NTFS\s+DisableDeleteNotify\s*=\s*(\d)");
        return match.Success ? match.Groups[1].Value == "0" : null;
    }

    private static bool? ReadWindowedVrr()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\DirectX\UserGpuPreferences");
        var match = Regex.Match(key?.GetValue("DirectXUserGlobalSettings") as string ?? "", @"VRROptimizeEnable=(\d)");
        return match.Success ? match.Groups[1].Value != "0" : null;
    }

    // ------------------------------------------------------------------ games and software

    private GameInstall[] ReadGames(IReadOnlyList<VolumeInfo> volumes) => (_games?.Invoke() ?? GameLibrary.Detect(DataCatalog.Games(), log))
        .Where(game => game.Game.Id != "obs")
        .Select(game => new GameInstall(game.Game.Name, game.ExecutablePath,
            volumes.FirstOrDefault(volume => game.ExecutablePath.StartsWith(volume.Letter, StringComparison.OrdinalIgnoreCase))?.Media ?? DiskMedia.Unknown,
            volumes.FirstOrDefault(volume => game.ExecutablePath.StartsWith(volume.Letter, StringComparison.OrdinalIgnoreCase))?.Nvme ?? false))
        .DistinctBy(game => game.Name)
        .ToArray();

    private static IEnumerable<string> InstalledPrograms()
    {
        const string uninstall = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall";
        var names = new List<string>();
        foreach (var (hive, view) in new[] { (RegistryHive.LocalMachine, RegistryView.Registry64), (RegistryHive.LocalMachine, RegistryView.Registry32), (RegistryHive.CurrentUser, RegistryView.Default) })
        {
            using var root = RegistryKey.OpenBaseKey(hive, view);
            using var key = root.OpenSubKey(uninstall);
            if (key is null)
                continue;
            foreach (var sub in key.GetSubKeyNames())
            {
                using var program = key.OpenSubKey(sub);
                if (program?.GetValue("DisplayName") is string name && name.Trim().Length > 0)
                    names.Add(name.Trim());
            }
        }
        return names;
    }

    // ------------------------------------------------------------------ PCIe link of the GPU (13.1)

    private static readonly Guid PciDeviceProperties = new("3AB22E31-8264-4b4e-9AF5-A8D2D8E33E62");
    private const uint CurrentLinkSpeed = 9, CurrentLinkWidth = 10, MaxLinkSpeed = 11, MaxLinkWidth = 12;

    /// <summary>
    /// Link of the GPU's PCI device. Radeon cards have an internal PCIe switch: the endpoint reports the internal link, so
    /// the topmost bridge of the same vendor (the card's upstream port in the slot) is used instead.
    /// </summary>
    private static PcieLink? ReadPcieLink(string instanceId)
    {
        if (CM_Locate_DevNodeW(out var node, instanceId, 0) != 0)
            return null;
        var vendor = Regex.Match(instanceId, @"VEN_([0-9A-F]{4})", RegexOptions.IgnoreCase).Groups[1].Value;
        var slot = node;
        while (CM_Get_Parent(out var parent, slot, 0) == 0 && DeviceId(parent) is { } parentId &&
               parentId.StartsWith(@"PCI\", StringComparison.OrdinalIgnoreCase) &&
               Regex.IsMatch(parentId, $@"VEN_{vendor}\b", RegexOptions.IgnoreCase))
            slot = parent;

        uint? Read(uint pid)
        {
            var key = new DevPropKey { FormatId = PciDeviceProperties, PropertyId = pid };
            var buffer = new byte[4];
            var size = (uint)buffer.Length;
            return CM_Get_DevNode_PropertyW(slot, ref key, out _, buffer, ref size, 0) == 0 && size == 4 ? BitConverter.ToUInt32(buffer) : null;
        }
        return Read(CurrentLinkWidth) is { } width && Read(MaxLinkWidth) is { } max
            ? new PcieLink((int)width, (int)max, (int)(Read(CurrentLinkSpeed) ?? 0), (int)(Read(MaxLinkSpeed) ?? 0))
            : null;
    }

    private static string? DeviceId(uint node)
    {
        var buffer = new char[400];
        return CM_Get_Device_IDW(node, buffer, buffer.Length, 0) == 0 ? new string(buffer).TrimEnd('\0') : null;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DevPropKey
    {
        public Guid FormatId;
        public uint PropertyId;
    }

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Locate_DevNodeW(out uint node, string deviceId, uint flags);

    [DllImport("cfgmgr32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Parent(out uint parent, uint node, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_Device_IDW(uint node, [Out] char[] buffer, int length, uint flags);

    [DllImport("cfgmgr32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int CM_Get_DevNode_PropertyW(uint node, ref DevPropKey key, out uint type, [Out] byte[] buffer, ref uint size, uint flags);

    // ------------------------------------------------------------------ display connection (13.12)

    /// <summary>GDI device name ("\\.\DISPLAY1") → how the monitor is connected, from the active display paths.</summary>
    private static Dictionary<string, DisplayConnection> ReadDisplayConnections()
    {
        const uint onlyActivePaths = 0x2;
        var result = new Dictionary<string, DisplayConnection>(StringComparer.OrdinalIgnoreCase);
        if (GetDisplayConfigBufferSizes(onlyActivePaths, out var pathCount, out var modeCount) != 0)
            return result;
        var paths = new DisplayConfigPathInfo[pathCount];
        var modes = new DisplayConfigModeInfo[modeCount];
        if (QueryDisplayConfig(onlyActivePaths, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0)
            return result;
        foreach (var path in paths.Take((int)pathCount))
        {
            var source = new DisplayConfigSourceDeviceName
            {
                Header = new DisplayConfigDeviceInfoHeader
                {
                    Type = 1, Size = (uint)Marshal.SizeOf<DisplayConfigSourceDeviceName>(), AdapterId = path.SourceAdapterId, Id = path.SourceId
                }
            };
            if (DisplayConfigGetDeviceInfo(ref source) != 0 || string.IsNullOrEmpty(source.ViewGdiDeviceName))
                continue;
            result[source.ViewGdiDeviceName] = path.OutputTechnology switch
            {
                5 => DisplayConnection.Hdmi,
                10 => DisplayConnection.DisplayPort,
                4 => DisplayConnection.Dvi,
                11 or 13 or 0x80000000 => DisplayConnection.Internal,
                _ => DisplayConnection.Other
            };
        }
        return result;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Luid
    {
        public uint Low;
        public int High;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DisplayConfigPathInfo
    {
        public Luid SourceAdapterId;
        public uint SourceId, SourceModeIndex, SourceFlags;
        public Luid TargetAdapterId;
        public uint TargetId, TargetModeIndex, OutputTechnology, Rotation, Scaling, RefreshNumerator, RefreshDenominator, ScanLineOrdering;
        public int TargetAvailable;
        public uint TargetFlags, Flags;
    }

    [StructLayout(LayoutKind.Sequential, Size = 64)]
    private struct DisplayConfigModeInfo
    {
        public uint InfoType, Id;
        public Luid AdapterId;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DisplayConfigDeviceInfoHeader
    {
        public uint Type, Size;
        public Luid AdapterId;
        public uint Id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayConfigSourceDeviceName
    {
        public DisplayConfigDeviceInfoHeader Header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string ViewGdiDeviceName;
    }

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] DisplayConfigPathInfo[] paths,
        ref uint modeCount, [Out] DisplayConfigModeInfo[] modes, IntPtr topologyId);

    [DllImport("user32.dll", ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSourceDeviceName request);
}

/// <summary>
/// NVIDIA Management Library from the installed driver (System32\nvml.dll). x64 only: NVIDIA ships no ARM64 NVML (F29.8). Read-only sensors; loaded on demand so PCs
/// without an NVIDIA driver are unaffected.
/// </summary>
internal static class Nvml
{
    public static bool IsAvailable()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 || !NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out var library))
            return false;
        try
        {
            if (!NativeLibrary.TryGetExport(library, "nvmlInit_v2", out var init) ||
                !NativeLibrary.TryGetExport(library, "nvmlShutdown", out var shutdown) ||
                Marshal.GetDelegateForFunctionPointer<Init>(init)() != 0)
                return false;
            return Marshal.GetDelegateForFunctionPointer<Shutdown>(shutdown)() == 0;
        }
        finally
        {
            NativeLibrary.Free(library);
        }
    }

    private delegate int Init();
    private delegate int Shutdown();
    private delegate int GetCount(out uint count);
    private delegate int GetHandle(uint index, out IntPtr device);
    private delegate int GetName(IntPtr device, [Out] byte[] name, uint length);
    private delegate int GetTemperature(IntPtr device, int sensor, out uint celsius);
    private delegate int GetUtilization(IntPtr device, out Utilization rates);
    private delegate int GetReasons(IntPtr device, out ulong reasons);
    private delegate int GetClock(IntPtr device, int clockType, out uint mhz);
    private delegate int GetMilliwatts(IntPtr device, out uint milliwatts);
    private delegate int GetBusWidth(IntPtr device, out uint bits);

    [StructLayout(LayoutKind.Sequential)]
    private struct Utilization
    {
        public uint Gpu, Memory;
    }

    private delegate int GetMemory(IntPtr device, out MemoryInfo memory);

    private delegate int GetEncoderUtilization(IntPtr device, out uint utilization, out uint samplingPeriodUs);

    [StructLayout(LayoutKind.Sequential)]
    private struct MemoryInfo
    {
        public ulong Total, Free, Used;
    }

    /// <summary>GPU name → VRAM use (nvmlDeviceGetMemoryInfo). Empty without an NVIDIA driver.</summary>
    public static Dictionary<string, (ulong Used, ulong Total, double UsedPercent)> ReadMemory()
    {
        var result = new Dictionary<string, (ulong Used, ulong Total, double UsedPercent)>(StringComparer.OrdinalIgnoreCase);
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 || !NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out var library))
            return result;
        try
        {
            T Function<T>(string name) where T : Delegate => NativeLibrary.TryGetExport(library, name, out var address)
                ? Marshal.GetDelegateForFunctionPointer<T>(address) : throw new EntryPointNotFoundException(name);
            if (Function<Init>("nvmlInit_v2")() != 0)
                return result;
            try
            {
                if (Function<GetCount>("nvmlDeviceGetCount_v2")(out var count) != 0)
                    return result;
                for (uint index = 0; index < count; index++)
                {
                    if (Function<GetHandle>("nvmlDeviceGetHandleByIndex_v2")(index, out var device) != 0)
                        continue;
                    var buffer = new byte[96];
                    if (Function<GetName>("nvmlDeviceGetName")(device, buffer, (uint)buffer.Length) != 0)
                        continue;
                    if (Function<GetMemory>("nvmlDeviceGetMemoryInfo")(device, out var memory) == 0 && memory.Total > 0)
                        result.TryAdd(System.Text.Encoding.UTF8.GetString(buffer).TrimEnd('\0').Trim(),
                            (memory.Used, memory.Total, 100d * memory.Used / memory.Total));
                }
            }
            finally
            {
                Function<Shutdown>("nvmlShutdown")();
            }
        }
        catch (EntryPointNotFoundException)
        {
            // Old driver without these functions: no VRAM alert.
        }
        finally
        {
            NativeLibrary.Free(library);
        }
        return result;
    }

    /// <summary>GPU name → sensors. Empty when there is no NVIDIA driver.</summary>
    public static Dictionary<string, GpuSensors> Read()
    {
        var result = new Dictionary<string, GpuSensors>(StringComparer.OrdinalIgnoreCase);
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 || !NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out var library))
            return result;
        try
        {
            T Function<T>(params string[] names) where T : Delegate
            {
                foreach (var name in names)
                    if (NativeLibrary.TryGetExport(library, name, out var address))
                        return Marshal.GetDelegateForFunctionPointer<T>(address);
                throw new EntryPointNotFoundException(names[0]);
            }

            if (Function<Init>("nvmlInit_v2")() != 0)
                return result;
            try
            {
                var getHandle = Function<GetHandle>("nvmlDeviceGetHandleByIndex_v2");
                var getName = Function<GetName>("nvmlDeviceGetName");
                var getTemperature = Function<GetTemperature>("nvmlDeviceGetTemperature");
                var getUtilization = Function<GetUtilization>("nvmlDeviceGetUtilizationRates");
                var getReasons = Function<GetReasons>("nvmlDeviceGetCurrentClocksEventReasons", "nvmlDeviceGetCurrentClocksThrottleReasons");
                var getMemory = NativeLibrary.TryGetExport(library, "nvmlDeviceGetMemoryInfo", out var memoryAddress)
                    ? Marshal.GetDelegateForFunctionPointer<GetMemory>(memoryAddress) : null;
                T? Optional<T>(string name) where T : Delegate =>
                    NativeLibrary.TryGetExport(library, name, out var address) ? Marshal.GetDelegateForFunctionPointer<T>(address) : null;
                var getClock = Optional<GetClock>("nvmlDeviceGetClockInfo");
                var getPower = Optional<GetMilliwatts>("nvmlDeviceGetPowerUsage");
                var getPowerLimit = Optional<GetMilliwatts>("nvmlDeviceGetEnforcedPowerLimit");
                var getBusWidth = Optional<GetBusWidth>("nvmlDeviceGetMemoryBusWidth");
                if (Function<GetCount>("nvmlDeviceGetCount_v2")(out var count) != 0)
                    return result;
                for (uint index = 0; index < count; index++)
                {
                    if (getHandle(index, out var device) != 0)
                        continue;
                    var buffer = new byte[96];
                    if (getName(device, buffer, (uint)buffer.Length) != 0)
                        continue;
                    var name = System.Text.Encoding.UTF8.GetString(buffer).TrimEnd('\0').Trim();
                    var hasTemperature = getTemperature(device, 0, out var temperature) == 0;
                    var hasUtilization = getUtilization(device, out var rates) == 0;
                    var hasReasons = getReasons(device, out var reasons) == 0;
                    var used = getMemory is not null && getMemory(device, out var memory) == 0 ? (ulong?)memory.Used : null;
                    // nvmlClockType_t: 0 graphics, 1 SM, 2 memory. Power is reported in milliwatts.
                    uint? Clock(int type) => getClock is not null && getClock(device, type, out var mhz) == 0 ? mhz : null;
                    double? Watts(GetMilliwatts? read) => read is not null && read(device, out var milliwatts) == 0 ? milliwatts / 1000d : null;
                    result.TryAdd(name, new GpuSensors(hasTemperature ? (int)temperature : 0, hasUtilization ? (int)rates.Gpu : 0,
                        hasReasons ? reasons : 0, used, hasTemperature, hasUtilization, hasReasons)
                    {
                        GraphicsClockMhz = Clock(0), SmClockMhz = Clock(1), MemoryClockMhz = Clock(2),
                        PowerWatts = Watts(getPower), PowerLimitWatts = Watts(getPowerLimit),
                        MemoryControllerPercent = hasUtilization ? (int)rates.Memory : null,
                        MemoryBusWidthBits = getBusWidth is not null && getBusWidth(device, out var bits) == 0 ? bits : null
                    });
                }
            }
            finally
            {
                Function<Shutdown>("nvmlShutdown")();
            }
        }
        finally
        {
            NativeLibrary.Free(library);
        }
        return result;
    }

    /// <summary>Checks whether the installed driver exports the encoder-specific NVML query.</summary>
    public static bool HasEncoderUtilization()
    {
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 ||
            !NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out var library))
            return false;
        try { return NativeLibrary.TryGetExport(library, "nvmlDeviceGetEncoderUtilization", out _); }
        finally { NativeLibrary.Free(library); }
    }

    /// <summary>GPU name → NVML encoder utilization in percent. Unsupported or invalid readings are omitted.</summary>
    public static IReadOnlyList<EncoderUsageReading> ReadEncoderUtilization()
    {
        var result = new List<EncoderUsageReading>();
        if (RuntimeInformation.ProcessArchitecture != Architecture.X64 ||
            !NativeLibrary.TryLoad(Path.Combine(Environment.SystemDirectory, "nvml.dll"), out var library))
            return result;
        try
        {
            T Function<T>(string name) where T : Delegate => NativeLibrary.TryGetExport(library, name, out var address)
                ? Marshal.GetDelegateForFunctionPointer<T>(address) : throw new EntryPointNotFoundException(name);
            if (Function<Init>("nvmlInit_v2")() != 0)
                return result;
            try
            {
                var getHandle = Function<GetHandle>("nvmlDeviceGetHandleByIndex_v2");
                var getName = Function<GetName>("nvmlDeviceGetName");
                var getUtilization = Function<GetEncoderUtilization>("nvmlDeviceGetEncoderUtilization");
                if (Function<GetCount>("nvmlDeviceGetCount_v2")(out var count) != 0)
                    return result;
                for (uint index = 0; index < count; index++)
                {
                    if (getHandle(index, out var device) != 0)
                        continue;
                    var buffer = new byte[96];
                    if (getName(device, buffer, (uint)buffer.Length) != 0 ||
                        getUtilization(device, out var percent, out var samplingPeriodUs) != 0 || percent > 100 || samplingPeriodUs == 0)
                        continue;
                    var name = System.Text.Encoding.UTF8.GetString(buffer).TrimEnd('\0').Trim();
                    if (name.Length > 0)
                        result.Add(new(name, percent,
                            $"NVML nvmlDeviceGetEncoderUtilization (sample window {samplingPeriodUs.ToString(CultureInfo.InvariantCulture)} µs)"));
                }
            }
            finally
            {
                Function<Shutdown>("nvmlShutdown")();
            }
        }
        catch (EntryPointNotFoundException)
        {
            // A driver can provide NVML sensors without the encoder query; PDH remains available as fallback.
        }
        finally
        {
            NativeLibrary.Free(library);
        }
        return result;
    }
}

/// <summary>Optional 20 s all-core load (13.8) while sampling the processor performance counters. Changes nothing.</summary>
internal static class CpuLoadTest
{
    private static readonly string[] Paths = [PerfCounterSource.Performance, PerfCounterSource.PerformanceLimit, PerfCounterSource.MaximumFrequency];

    public static CpuLoadSample Run(TimeSpan duration, CancellationToken cancel = default)
    {
        cancel.ThrowIfCancellationRequested();
        using var counters = PdhCounterQuery.Open(Paths)
            ?? throw new InvalidOperationException(Strings.T("memory.perfUnavailable"));
        using var stop = CancellationTokenSource.CreateLinkedTokenSource(cancel);
        var workers = Enumerable.Range(0, Environment.ProcessorCount).Select(_ => new Thread(() =>
        {
            var value = 1.0;
            while (!stop.IsCancellationRequested)
                for (var step = 0; step < 100_000; step++)
                    value = Math.Sqrt(value + step) * 1.000001;
            GC.KeepAlive(value);
        }) { IsBackground = true, Priority = ThreadPriority.BelowNormal }).ToArray();
        foreach (var worker in workers)
            worker.Start();

        var samples = new List<(double Performance, double Limit, double Frequency)>();
        var elapsed = Stopwatch.StartNew();
        var warmup = TimeSpan.FromSeconds(3);
        var interval = TimeSpan.FromSeconds(1);
        try
        {
            while (elapsed.Elapsed + interval <= duration && !stop.Token.WaitHandle.WaitOne(interval))
            {
                if (counters.Collect() && elapsed.Elapsed >= warmup && counters.Read(PerfCounterSource.Performance) is double performance &&
                    counters.Read(PerfCounterSource.PerformanceLimit) is double limit && counters.Read(PerfCounterSource.MaximumFrequency) is double frequency)
                    samples.Add((performance, limit, frequency));
            }
        }
        finally
        {
            stop.Cancel();
            foreach (var worker in workers)
                worker.Join();
        }
        cancel.ThrowIfCancellationRequested();
        if (samples.Count == 0)
            throw new InvalidOperationException(Strings.T("memory.perfUnavailable"));
        return new CpuLoadSample((elapsed.Elapsed - warmup).TotalSeconds, samples.Average(sample => sample.Performance),
            samples.Min(sample => sample.Limit), samples.Average(sample => sample.Frequency));
    }
}
