using System.Globalization;
namespace NovaisBoost.Core.Telemetry;

/// <summary>Converts existing measurements without replacing absent data with zero.</summary>
public static class ExistingMetrics
{
    public static IEnumerable<MetricSample> Hardware(HardwareSnapshot pc, string architecture)
    {
        var timestamp = pc.CapturedAt;
        foreach (var gpu in pc.Gpus)
        {
            if (gpu.Sensors is { } sensors)
            {
                const string nvml = "NVML";
                yield return Number("GP-01", timestamp, sensors.HasUtilization ? sensors.UtilizationPercent : null, nvml, gpu.Name);
                yield return Number("GP-05", timestamp, sensors.HasTemperature ? sensors.TemperatureC : null, nvml, gpu.Name);
                yield return Number("GP-11", timestamp, sensors.HasClockReasons ? Flag(sensors.ThermalLimited) : null, nvml, gpu.Name);
                yield return Number("GP-12", timestamp, sensors.HasClockReasons ? Flag(sensors.PowerLimited) : null, nvml, gpu.Name);
                yield return Number("GP-13", timestamp, sensors.VramUsedBytes, "NVML nvmlDeviceGetMemoryInfo", gpu.Name);
                foreach (var sample in NvmlExtras(sensors, timestamp, gpu.Name))
                    yield return sample;
            }
            if (gpu.Pcie is { } pcie)
            {
                const string cfgmgr = "CfgMgr32 CM_Get_DevNode_PropertyW";
                yield return Number("GP-19", timestamp, pcie.CurrentGeneration, cfgmgr, gpu.Name);
                yield return Number("GP-20", timestamp, pcie.CurrentWidth, cfgmgr, gpu.Name);
            }
        }

        if (pc.Memory is { } memory)
        {
            var moduleSource = memory.ModuleSource ?? "SMBIOS / Win32_PhysicalMemory";
            yield return Number("RM-01", timestamp, memory.TotalBytes, memory.UsageKnown ? "GetPerformanceInfo" : moduleSource);
            yield return Number("RM-02", timestamp, memory.UsageKnown ? memory.AvailableBytes : null, "GetPerformanceInfo");
            yield return Number("RM-05", timestamp, memory.UsedPercent, "GetPerformanceInfo");
            foreach (var module in memory.Modules)
            {
                // BUG-16: boards name the slot of each channel "DIMM 1"; the bank keeps the modules apart.
                var name = module.Bank is { Length: > 0 } bank ? $"{bank} / {module.Slot}" : module.Slot;
                if (module.ConfiguredMts > 0)
                    yield return Number("RM-06", timestamp, module.ConfiguredMts, moduleSource, name);
                yield return Number("RM-14", timestamp, module.Ranks, "SMBIOS type 17 Attributes", name);
                var cl = MemoryPartNumbers.NominalCasLatency(module.Manufacturer, module.PartNumber);
                yield return new MetricSample("RM-08", timestamp, cl, "Part number (XMP/EXPO nominal)",
                    cl.HasValue ? MetricQuality.Estimated : MetricQuality.Unavailable, name);
            }
            var slots = DataCatalog.MemorySlots();
            var channels = memory.Modules.Select(module => KnownSoftware.ChannelOf(module, pc.Board?.Manufacturer, slots)).ToArray();
            if (channels.Length > 0 && channels.All(channel => channel is not null))
                yield return new("RM-13", timestamp, channels.Distinct().Count(), $"{moduleSource} + data/memory-slots.json", MetricQuality.Estimated);
        }

        foreach (var disk in pc.Deep?.Reliability ?? [])
        {
            yield return Number("DK-10", timestamp, disk.TemperatureC, "MSFT_StorageReliabilityCounter", disk.Name);
            if (disk.Wear is >= 0)
                yield return Number("DK-11", timestamp, Math.Max(0, 100 - disk.Wear.Value), "MSFT_StorageReliabilityCounter.Wear", disk.Name);
            yield return Number("DK-12", timestamp, disk.ReadErrorsUncorrected, "MSFT_StorageReliabilityCounter.ReadErrorsUncorrected", disk.Name);
        }
        yield return Number("DK-15", timestamp, Flag(pc.Deep?.TrimEnabled), "fsutil behavior query DisableDeleteNotify");
        if (pc.Deep?.Events is { } events)
        {
            const string eventSource = "Windows Event Log, preceding 30 days";
            yield return Number("HW-01", timestamp, events.WheaCorrected, "WHEA-Logger event IDs 17, 19 and 47, System log / " + eventSource);
            yield return Number("HW-02", timestamp, events.DisplayResets, "Display event ID 4101, System log / " + eventSource, "event-4101");
            yield return Number("HW-02", timestamp, events.LiveKernelReports, "%SystemRoot%\\LiveKernelReports recent dump files / " + eventSource, "live-kernel-report-files");
            yield return Number("HW-02", timestamp, events.VideoLiveKernelReports, "WATCHDOG-named files under the default or configured LiveKernelReports path / " + eventSource, "video-watchdog-dump-files");
            var gameCrashes = GameCrashMatcher.Summarize(pc.Deep.Games ?? [], events.GameCrashEvents ?? [], timestamp, events.Days);
            foreach (var game in pc.Deep.Games ?? [])
            {
                var crashes = gameCrashes.FirstOrDefault(summary => string.Equals(summary.ExecutablePath, game.Path, StringComparison.OrdinalIgnoreCase));
                yield return Number("HW-03", timestamp, events.GameCrashEvents is null ? null : crashes?.Count ?? 0,
                    "Application Error 1000 / Application Hang 1002, Application log / " + eventSource, game.Name);
            }
        }
        yield return Audio(pc.Deep?.Audio, pc.CapturedAt);
        foreach (var device in pc.Deep?.Storage?.Devices ?? [])
        {
            if (device.Pcie is { } pcie)
            {
                yield return Number("DK-13", timestamp, pcie.CurrentGeneration, "CfgMgr32 DEVPKEY_PciDevice_CurrentLinkSpeed", device.Name);
                yield return Number("DK-14", timestamp, pcie.CurrentWidth, "CfgMgr32 DEVPKEY_PciDevice_CurrentLinkWidth", device.Name);
            }
            yield return Text("DK-16", timestamp, device.Driver, "Win32_SystemDriver / driverquery", device.Name);
        }

        var system = pc.Deep?.System;
        yield return Number("SY-04", timestamp, system?.BootDurationMs, "Diagnostics-Performance Event ID 100 BootDuration");
        yield return Number("SY-07", timestamp, system?.ServiceCount, "Win32_Service StartMode/DelayedAutoStart × data/critical-services.json");
        yield return Number("SY-09", timestamp, system?.ThirdPartyScheduledTaskCount, "Task Scheduler schtasks /query XML (third-party tasks)");
        yield return Number("SY-16", timestamp, Flag(system?.VbsRunning), "Win32_DeviceGuard.VirtualizationBasedSecurityStatus");
        yield return Number("SY-18", timestamp, Flag(system?.HypervisorPresent), "Win32_ComputerSystem.HypervisorPresent");
        yield return Number("SY-21", timestamp, system?.FirewallProfiles is { } total && system.FirewallEnabledProfiles is { } firewallEnabled
            ? firewallEnabled : null, "MSFT_NetFirewallProfile.Enabled", "enabled profiles");
        var pending = (system?.UpdatesPending, system?.RestartPending) switch
        {
            (true, _) or (_, true) => true,
            (false, false) => false,
            _ => (bool?)null
        };
        yield return Number("SY-22", timestamp, Flag(pending), "Windows Update local cache + reboot-required registry keys");
        yield return Number("SY-23", timestamp, system?.DevicesWithErrors, "Win32_PnPEntity.ConfigManagerErrorCode");
        yield return Number("SY-25", timestamp, system?.TimerResolutionMs, "ntdll NtQueryTimerResolution (read-only; current interval)");
        foreach (var device in system?.MsiDevices ?? [])
            yield return Number("SY-26", timestamp, Flag(device.Supported),
                @"HKLM\SYSTEM\CurrentControlSet\Enum\<device>\Device Parameters\Interrupt Management\MessageSignaledInterruptProperties\MSISupported (support flag, not active mode)", device.Name);
        if (system is not null && (system.CoreParkingMinCoresAc is not null || system.CoreParkingMinCoresDc is not null))
        {
            var parking = string.Join("; ", new[]
            {
                system.CoreParkingMinCoresAc is { } acValue ? global::NovaisBoost.Core.Strings.T("metrics.coreParkingAc", acValue) : null,
                system.CoreParkingMinCoresDc is { } dcValue ? global::NovaisBoost.Core.Strings.T("metrics.coreParkingDc", dcValue) : null
            }.OfType<string>());
            yield return Text("SY-27", timestamp, parking, "powercfg active scheme / processor CPMinCores", "core-parking");
        }
        if (system?.EcoQosProcesses is { } ecoQos)
        {
            yield return Text("SY-27", timestamp, global::NovaisBoost.Core.Strings.T("metrics.ecoQosProcesses", ecoQos,
                    system.EcoQosProcessesReadable?.ToString(CultureInfo.GetCultureInfo(global::NovaisBoost.Core.Strings.Language)) ?? "—"),
                "GetProcessInformation(ProcessPowerThrottling), Windows 11", "ecoqos");
        }

        yield return Text("SY-01", timestamp, pc.Os.DisplayVersion is { Length: > 0 } version ? $"{version} ({pc.Os.Build})" : pc.Os.Build,
            "DisplayVersion + Environment.OSVersion");
        yield return Text("SY-02", timestamp, pc.Os.Caption == "Windows" ? null : pc.Os.Caption, "Win32_OperatingSystem.Caption");
        yield return Text("SY-03", timestamp, architecture, "RuntimeInformation.OSArchitecture");
        yield return Text("SY-13", timestamp, pc.PowerPlan?.Name, "powercfg /getactivescheme");
        yield return Number("SY-14", timestamp, Flag(pc.Flags.GameMode), "GameBar AutoGameModeEnabled");
        yield return Number("SY-15", timestamp, Flag(pc.Flags.HardwareGpuScheduling), "GraphicsDrivers HwSchMode");
        yield return Number("SY-17", timestamp, Flag(pc.Flags.MemoryIntegrity), "Win32_DeviceGuard.SecurityServicesRunning");
        yield return Number("SY-19", timestamp, Flag(pc.Flags.MemoryIntegrity), "Win32_DeviceGuard.SecurityServicesRunning (HVCI)");
        yield return Text("SY-20", timestamp, pc.Flags.Antivirus is { } products ? string.Join("; ", products) : null,
            "SecurityCenter2 AntivirusProduct");
        yield return Number("SY-24", timestamp, pc.Os.Uptime.TotalSeconds, "Environment.TickCount64");

        foreach (var network in pc.Networks.Where(network => network.Connected && network.LinkBitsPerSecond > 0))
            yield return Number("NW-07", timestamp, network.LinkBitsPerSecond, "MSFT_NetAdapter", network.Name);
        foreach (var nic in pc.Deep?.Nics ?? [])
        {
            var rss = nic.RssEnabled is bool enabled ? $"RSS={enabled}" : null;
            var buffers = nic.ReceiveBuffers is int count ? FormattableString.Invariant($"ReceiveBuffers={count}") : null;
            yield return Text("NW-08", timestamp, string.Join("; ", new[] { rss, buffers }.OfType<string>()), "Network adapter class registry", nic.Name);
        }

        foreach (var display in pc.Displays)
        {
            yield return Number("DS-01", timestamp, Positive(display.CurrentHz), "EnumDisplaySettings current mode", display.Name + ":current");
            yield return Number("DS-01", timestamp, Positive(display.MaxHz), "EnumDisplaySettings modes at current resolution", display.Name + ":maximum");
            yield return Text("DS-04", timestamp, DisplayConnectionText(display.Connection),
                "QueryDisplayConfig DISPLAYCONFIG_PATH_INFO.outputTechnology", display.Name);
        }
    }

    /// <summary>F36.7: clocks, power, power limit, memory controller load and estimated bandwidth from NVML.</summary>
    public static IEnumerable<MetricSample> NvmlExtras(GpuSensors sensors, DateTimeOffset timestamp, string gpu)
    {
        yield return Number("GP-02", timestamp, sensors.GraphicsClockMhz, "NVML nvmlDeviceGetClockInfo(GRAPHICS)", gpu);
        yield return Number("GP-03", timestamp, sensors.MemoryClockMhz, "NVML nvmlDeviceGetClockInfo(MEM)", gpu);
        yield return Number("GP-04", timestamp, sensors.SmClockMhz, "NVML nvmlDeviceGetClockInfo(SM)", gpu);
        yield return Number("GP-08", timestamp, sensors.PowerWatts, "NVML nvmlDeviceGetPowerUsage", gpu);
        yield return Number("GP-09", timestamp, sensors.PowerLimitWatts, "NVML nvmlDeviceGetEnforcedPowerLimit", gpu);
        yield return Number("GP-16", timestamp, sensors.MemoryControllerPercent, "NVML nvmlDeviceGetUtilizationRates.memory", gpu);
        var bandwidth = sensors.MemoryBandwidthBytesPerSecond;
        yield return new MetricSample("GP-15", timestamp, bandwidth, "NVML bus width × memory clock × 2 × controller load",
            bandwidth.HasValue ? MetricQuality.Estimated : MetricQuality.Unavailable, gpu);
    }

    public static IEnumerable<MetricSample> Frames(FrameStats stats, IReadOnlyList<FrameSample> frames, DateTimeOffset timestamp,
        FrameInsights? insights = null)
    {
        const string source = "PresentMon CSV";
        yield return Number("FR-01", timestamp, stats.AverageFps, source);
        yield return Number("FR-02", timestamp, stats.OnePercentLowFps, source, "slowest-mean");
        yield return Number("FR-02", timestamp, stats.OnePercentLowPercentileFps, source, "percentile");
        yield return Number("FR-03", timestamp, stats.PointOnePercentLowFps, source, "slowest-mean");
        yield return Number("FR-03", timestamp, stats.PointOnePercentLowPercentileFps, source, "percentile");
        yield return Number("FR-04", timestamp, stats.AverageFrameTimeMs, source);
        yield return Number("FR-05", timestamp, stats.P99FrameTimeMs, source);
        yield return Number("FR-06", timestamp, stats.PointOnePercentLowPercentileFps is > 0 ? 1000 / stats.PointOnePercentLowPercentileFps : null, source);
        yield return Number("FR-08", timestamp, stats.Stutters, source);
        yield return Number("FR-11", timestamp, stats.DurationSeconds > 0 ? 60 * stats.Stutters / stats.DurationSeconds : null, source);
        yield return Number("LT-01", timestamp, stats.AveragePcLatencyMs, "PresentMon MsPCLatency");
        yield return Number("LT-02", timestamp, stats.AverageClickToPhotonMs, "PresentMon MsClickToPhotonLatency");
        var busy = frames.Select(frame => frame.GpuBusyMs).OfType<double>().Where(value => value >= 0 && double.IsFinite(value)).Order().ToArray();
        yield return Number("GP-17", timestamp, busy.Length < 10 ? null : FrameAnalysis.Median(busy), "PresentMon MsGPUBusy");
        var modes = frames.Select(frame => frame.PresentMode).Where(mode => !string.IsNullOrWhiteSpace(mode)).ToArray();
        var presentMode = modes.GroupBy(mode => mode!, StringComparer.OrdinalIgnoreCase)
            .OrderByDescending(group => group.Count()).ThenBy(group => group.Key, StringComparer.OrdinalIgnoreCase).FirstOrDefault()?.Key;
        yield return Text("DS-03", timestamp, presentMode, "PresentMon PresentMode (frame capture)");
        var mpoObservations = modes.Count(IsHardwareComposedIndependentFlip);
        yield return Number("DS-05", timestamp, modes.Length == 0 ? null : 100d * mpoObservations / modes.Length,
            "PresentMon Hardware_Composed_Independent_Flip observations", "captured-frames-percent");
        if (insights is null)
            yield break;

        yield return Number("FR-07", timestamp, insights.FrameTimeStdDevMs, source, "stddev");
        yield return Number("FR-09", timestamp, insights.PacingMs, insights.AnimationErrorMs is null
            ? "PresentMon CSV: mean |Δ frame time|" : "PresentMon MsAnimationError", insights.AnimationErrorMs is null ? "frame-delta" : "animation-error");
        foreach (var point in insights.Percentiles.Where(point => point.Percentile is 0.5 or 0.9 or 0.95 or 0.99))
            yield return Number("FR-10", timestamp, point.FrameTimeMs, source, "p" + (point.Percentile * 100).ToString("0", CultureInfo.InvariantCulture));
        yield return Number("FR-12", timestamp, insights.DroppedFrames, "PresentMon MsUntilDisplayed / DisplayedTime = NA");
        yield return Number("FR-13", timestamp, insights.RenderQueueMs, "PresentMon MsGPULatency");
        var latency = insights.Latency;
        yield return Number("LT-03", timestamp, latency?.GameMs, "PresentMon MsCPUBusy");
        yield return Number("LT-04", timestamp, latency?.RenderMs, "PresentMon MsGPUTime");
        yield return Number("LT-05", timestamp, latency?.QueueMs, "PresentMon MsGPULatency − MsCPUBusy");
        yield return Number("LT-06", timestamp, latency?.TotalMs, "PresentMon MsCPUBusy + MsUntilDisplayed");
        yield return Number("LT-02", timestamp, latency?.AllInputToPhotonMs, "PresentMon MsAllInputToPhotonLatency", "all-input");
    }

    public static MetricSample EnergyEfficiency(double? fps, IReadOnlyList<BatteryPowerSample> samples, double warmupSeconds,
        DateTimeOffset timestamp) => Number("EN-01", timestamp,
        EnergyEfficiencyAnalysis.FpsPerWatt(fps, samples, warmupSeconds),
        "PresentMon + CallNtPowerInformation(SystemBatteryState), battery discharge only");

    public static MetricSample EnergyEfficiency(double? fps, BatteryTelemetryReading? battery, DateTimeOffset timestamp,
        string? game = null) => Number("EN-01", timestamp, EnergyEfficiencyAnalysis.FpsPerWatt(fps, battery),
        "PresentMon + CallNtPowerInformation(SystemBatteryState), battery discharge only", game);

    public static IEnumerable<MetricSample> DriverLatency(KernelLatencyReport report, DateTimeOffset timestamp)
    {
        foreach (var driver in report.ByMax.Concat(report.ByTotal).DistinctBy(driver => driver.Module, StringComparer.OrdinalIgnoreCase))
        {
            if (driver.DpcCount > 0)
                yield return Number("LT-10", timestamp, driver.MaxDpcMicroseconds, "Windows ETW DPC", driver.Module);
            if (driver.IsrCount > 0)
                yield return Number("LT-11", timestamp, driver.MaxIsrMicroseconds, "Windows ETW ISR", driver.Module);
        }
        yield return Number("LT-09", timestamp, report.UsbController is { } usb ? usb.MaxMicroseconds / 1000 : null,
            "Windows ETW DPC/ISR of USBXHCI.SYS", report.UsbController?.Module);
        var scheduling = report.Scheduling;
        yield return Number("LT-12", timestamp, scheduling?.ReadyToRunP99Microseconds, "Windows ETW ReadyThread to CSwitch", "p99");
        yield return Number("LT-12", timestamp, scheduling?.ReadyToRunP50Microseconds, "Windows ETW ReadyThread to CSwitch", "p50");
        yield return Number("CP-18", timestamp, scheduling?.ReadyToRunMeanMicroseconds, "Windows ETW ReadyThread to CSwitch");
        yield return Number("CP-17", timestamp, scheduling?.MigrationsPerSecond, "Windows ETW CSwitch (processor change)");
        var placement = report.GamePlacement;
        if (placement?.Games.Count > 0)
            foreach (var game in placement.Games)
                yield return Number("CP-21", timestamp, game.ContextSwitches > 0 ? game.OutsidePreferredPercent : null,
                    "Windows ETW CSwitch + CPU Sets + processor topology; outside preferred set is a switch-count ratio",
                    game.Game);
        else
            yield return Number("CP-21", timestamp, null,
                "Windows ETW CSwitch + CPU Sets + processor topology; unavailable without classified topology and known game events");
        var saturation = report.GameSaturation;
        if (saturation?.Games.Count > 0)
            foreach (var game in saturation.Games)
                yield return Number("CP-22", timestamp, game.CpuPercent,
                    "Windows ETW CSwitch-in/out elapsed runtime divided by the explicit capture duration; partial boundary slices omitted",
                    game.Game);
        else
            yield return Number("CP-22", timestamp, null,
                "Windows ETW CSwitch-in/out; unavailable without completed intervals for known game threads");
    }

    public static IEnumerable<MetricSample> Ping(PingStats stats, string target, DateTimeOffset timestamp)
    {
        var received = stats.Received > 0;
        yield return Number("NW-01", timestamp, received ? stats.AverageMs : null, "ICMP echo", target);
        yield return Number("NW-02", timestamp, received ? stats.JitterMs : null, "ICMP echo", target);
        yield return Number("NW-03", timestamp, stats.Sent > 0 ? stats.LossPercent : null, "ICMP echo", target);
    }

    /// <summary>F37.1: the NW-09 text of the connected Wi-Fi adapter, or unavailable without one.</summary>
    public static MetricSample Wifi(WifiReport? report, DateTimeOffset timestamp) =>
        Text("NW-09", timestamp, report is null ? null : WifiAnalysis.Summary(report.Connection), "WlanQueryInterface + WlanGetNetworkBssList");

    /// <summary>F37.5: ping, jitter and loss measured while the frames were captured (dimension "capture").</summary>
    public static IEnumerable<MetricSample> CaptureNetwork(NetworkDuringCapture capture, DateTimeOffset timestamp)
    {
        const string source = "ICMP echo during the frame capture";
        yield return Number("NW-01", timestamp, capture.Probes > capture.LossPercent ? capture.AveragePingMs : null, source, "capture");
        yield return Number("NW-02", timestamp, capture.JitterMs, source, "capture");
        yield return Number("NW-03", timestamp, capture.LossPercent, source, "capture");
    }

    public static IEnumerable<MetricSample> CaptureAttributions(IReadOnlyList<FrameSpikeAttribution> attributions, DateTimeOffset timestamp)
    {
        foreach (var spike in attributions)
        {
            var text = spike.Process is { } process
                ? global::NovaisBoost.Core.Strings.T("metrics.captureSpikeProcess", process,
                    spike.CpuPercent?.ToString("0.0", CultureInfo.GetCultureInfo(global::NovaisBoost.Core.Strings.Language)) ?? "—",
                    spike.IoBytesPerSecond is { } io
                        ? (io / 1_048_576d).ToString("0.00", CultureInfo.GetCultureInfo(global::NovaisBoost.Core.Strings.Language)) + " MiB/s" : "—",
                    spike.FrameTimeMs.ToString("0.0", CultureInfo.GetCultureInfo(global::NovaisBoost.Core.Strings.Language)))
                : global::NovaisBoost.Core.Strings.T("metrics.captureSpikeUnavailable",
                    spike.FrameTimeMs.ToString("0.0", CultureInfo.GetCultureInfo(global::NovaisBoost.Core.Strings.Language)));
            yield return Text("SY-28", timestamp, text, "Sampled process CPU + GetProcessIoCounters; temporal correlation only",
                $"spike-{spike.FrameIndex + 1}");
        }
    }

    /// <summary>F37.2: the NW-10 text of a traceroute (hops, destination latency and persistent loss), or unavailable.</summary>
    public static MetricSample Route(TracerouteReport? report, DateTimeOffset timestamp) =>
        Text("NW-10", timestamp, report is { Hops.Count: > 0 } ? TracerouteAnalysis.Summary(report) : null, "ICMP traceroute", report?.Target);

    /// <summary>F45.3: stores only whether STUN replied; the mapped public endpoint is displayed but never written to telemetry.</summary>
    public static MetricSample NatUpnp(NatUpnpReport report, DateTimeOffset timestamp)
    {
        ArgumentNullException.ThrowIfNull(report);
        var hasReading = report.Upnp is { Available: true, StaticPortMappingCount: >= 0 } || report.StunQueried;
        return Text("NW-11", timestamp, hasReading ? NatUpnpAnalysis.Summary(report) : null,
            "IUPnPNAT mapping count + optional STUN Binding Response (endpoint omitted)");
    }

    /// <summary>F45.4: default WASAPI endpoint mix formats and periods; unavailable endpoints stay explicit.</summary>
    public static MetricSample Audio(AudioFormatReport? report, DateTimeOffset timestamp) =>
        Text("AU-01", timestamp, report is { Render: not null } or { Capture: not null } ? AudioFormatAnalysis.Summary(report) : null,
            "WASAPI IAudioClient::GetMixFormat + GetDevicePeriod (default eConsole render/capture endpoints)");

    /// <summary>F45.3: counts exact WLAN AutoConfig scan-request events only while a catalogued game process is active.</summary>
    public static MetricSample WlanScans(WlanScanReport report, DateTimeOffset timestamp)
    {
        ArgumentNullException.ThrowIfNull(report);
        return Number("NW-12", timestamp, report.GameProcessObserved ? report.ScansDuringGame : null,
            "Microsoft-Windows-WLAN-AutoConfig ETW event 14041 during a known game process", "capture");
    }

    /// <summary>NW-04: the larger latency increase of the download and (when measured) upload loads.</summary>
    public static MetricSample Bufferbloat(PingStats idle, PingStats loaded, DateTimeOffset timestamp, PingStats? uploadLoaded = null)
    {
        var increases = new[] { NetworkAnalysis.AddedLatencyMs(idle, loaded), uploadLoaded is null ? null : NetworkAnalysis.AddedLatencyMs(idle, uploadLoaded) }
            .OfType<double>().ToArray();
        return Number("NW-04", timestamp, increases.Length == 0 ? null : increases.Max(),
            uploadLoaded is null ? "ICMP echo idle vs. during download" : "ICMP echo idle vs. during download and upload (worst)");
    }

    public static IEnumerable<MetricSample> Dns(IEnumerable<DnsResult> results, DateTimeOffset timestamp) =>
        results.Select(result => Number("NW-05", timestamp, double.IsFinite(result.MedianMs) ? result.MedianMs : null,
            "DNS query median", $"{result.Name} {result.Server}"));

    public static IEnumerable<MetricSample> GameServers(IEnumerable<(string Name, PingStats Stats)> results, DateTimeOffset timestamp) =>
        results.Select(result => Number("NW-06", timestamp, result.Stats.Received > 0 ? result.Stats.AverageMs : null,
            "Valve SDR relays / TCP connect to game regions", result.Name));

    public static MetricSample Polling(PollingResult result, DateTimeOffset timestamp) =>
        Number("LT-07", timestamp, result.AverageHz, "Raw Input WM_INPUT timestamps");

    /// <summary>F35.7: the polling rate each USB keyboard (LT-08) and mouse (LT-07) asks the host for, from bInterval.</summary>
    public static IEnumerable<MetricSample> UsbPolling(IEnumerable<UsbPollingResult> devices, DateTimeOffset timestamp) =>
        devices.Select(device => Number(device.Kind == UsbDeviceKind.Keyboard ? "LT-08" : "LT-07", timestamp, device.PollingHz,
            "USB hub IOCTL_USB_GET_NODE_CONNECTION_INFORMATION_EX (bInterval)", device.Name));

    public static MetricSample QuickBench(QuickBenchResult result, DateTimeOffset timestamp) =>
        Number("DK-05", timestamp, result.DiskMbps > 0 && double.IsFinite(result.DiskMbps) ? result.DiskMbps : null,
            "Quick bench uncached sequential read (FILE_FLAG_NO_BUFFERING)", "C:");

    public static IEnumerable<MetricSample> QuickBenchStorage(QuickBenchResult result, DateTimeOffset timestamp)
    {
        yield return Number("DK-01", timestamp, Positive(result.DiskMbps), "Quick bench sequential read (temporary file, FILE_FLAG_NO_BUFFERING)", "C:");
        yield return Number("DK-02", timestamp, Positive(result.DiskWriteMbps), "Quick bench sequential write (temporary file, FILE_FLAG_NO_BUFFERING)", "C:");
        yield return Number("DK-03", timestamp, Positive(result.RandomReadIops), "Quick bench 4 KiB random read (FILE_FLAG_NO_BUFFERING)", "C:");
        yield return Number("DK-04", timestamp, Positive(result.RandomWriteIops), "Quick bench 4 KiB random write (FILE_FLAG_NO_BUFFERING)", "C:");
        yield return Number("DK-06", timestamp, Positive(result.DiskWriteMbps), "Quick bench sequential write (temporary file, FILE_FLAG_NO_BUFFERING)", "C:");

        static double? Positive(double? value) => value is > 0 and var number && double.IsFinite(number) ? number : null;
    }

    public static MetricSample Startup(int enabledEntries, DateTimeOffset timestamp) =>
        Number("SY-08", timestamp, enabledEntries, "Run keys, Startup folders and StartupApproved");

    public static MetricSample Number(string id, DateTimeOffset time, double? value, string source, string? dimension = null) =>
        new(id, time, value, source, value.HasValue ? MetricQuality.Measured : MetricQuality.Unavailable, dimension);

    private static MetricSample Text(string id, DateTimeOffset time, string? value, string source, string? dimension = null) =>
        string.IsNullOrWhiteSpace(value) ? new(id, time, null, source, MetricQuality.Unavailable, dimension)
            : new(id, time, null, source, Dimension: dimension, Text: value);

    private static double? Flag(bool? value) => value switch { true => 1, false => 0, _ => null };

    private static string? DisplayConnectionText(DisplayConnection connection) => connection switch
    {
        DisplayConnection.Hdmi => "HDMI",
        DisplayConnection.DisplayPort => "DisplayPort",
        DisplayConnection.Dvi => "DVI",
        DisplayConnection.Internal => global::NovaisBoost.Core.Strings.T("display.connection.internal"),
        DisplayConnection.Other => global::NovaisBoost.Core.Strings.T("display.connection.other"),
        _ => null
    };

    private static double? Positive(int value) => value > 0 ? value : null;

    private static bool IsHardwareComposedIndependentFlip(string? mode) => mode is not null &&
        (mode.Contains("Hardware_Composed_Independent_Flip", StringComparison.OrdinalIgnoreCase) ||
         mode.Contains("Hardware Composed: Independent Flip", StringComparison.OrdinalIgnoreCase));
}
