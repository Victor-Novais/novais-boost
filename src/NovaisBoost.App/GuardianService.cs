using System.Diagnostics;
using Microsoft.Win32;
using NovaisBoost.Core;
using NovaisBoost.Core.Telemetry;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>
/// Background loop (F17): waits for process start events (no polling while idle), applies GuardianPolicy while a game runs
/// and restores everything it changed when the game closes or the Guardian stops.
/// </summary>
internal sealed class GuardianService(GuardianPolicy policy, IActionLog log, bool echo, IGuardianRuntime runtime,
    Action? onTick = null)
{
    private static readonly TimeSpan ActiveTick = TimeSpan.FromSeconds(2);
    private static readonly TimeSpan IdleFallback = TimeSpan.FromSeconds(15);

    private readonly Dictionary<int, (string Name, ProcessPriorityClass Original)> _changed = [];
    private readonly Dictionary<int, string> _efficiency = [];
    private readonly Dictionary<int, string> _cpuSets = [];
    private readonly Dictionary<int, TimeSpan> _cpu = [];
    private readonly LeakTracker _leaks = new();
    private DateTime _lastSample = DateTime.UtcNow;
    private DateTimeOffset? _lastPurge;
    private DateTimeOffset _lastAlert = DateTimeOffset.MinValue;
    private Guid? _previousPlan;
    private PowerSource? _lastPowerSource;
    private bool _gameRunning;
    private bool _warnedMemoryLists;
    private TelemetrySession? _measurements;

    internal IReadOnlyList<MetricSeriesReport> TelemetryReport() => _measurements?.Report() ?? [];

    public void Run(CancellationToken cancel)
    {
        using var mutex = new Mutex(true, @"Global\NOVAISboostGuardian", out var owner);
        if (!owner)
        {
            Say(global::NovaisBoost.Core.Strings.T("legacy.5ce7359c03338019"));
            return;
        }
        using var starts = ProcessStartEvents.TryCreate(log);
        using var idle = starts is null ? new ManualResetEvent(false) : null;
        Say(starts is null ? global::NovaisBoost.Core.Strings.T("legacy.693a4571049f3afa")
            : global::NovaisBoost.Core.Strings.T("legacy.6ae64ac7b385f1c1"));
        RunWhile(() => !cancel.IsCancellationRequested, active =>
        {
            if (active)
                cancel.WaitHandle.WaitOne(ActiveTick);
            else
                WaitHandle.WaitAny([cancel.WaitHandle, starts?.Signal ?? idle!], IdleFallback);
            starts?.Signal.Reset();
        });
    }

    internal void RunWhile(Func<bool> running, Action<bool> wait)
    {
        try
        {
            while (running())
            {
                Tick();
                onTick?.Invoke();
                wait(_gameRunning);
            }
        }
        finally
        {
            RestoreAll();
            Say(global::NovaisBoost.Core.Strings.T("guardian.stopped"));
        }
    }

    private void Tick()
    {
        var samples = Sample();
        var gameRunning = samples.Any(sample => policy.IsGame(sample.Name));
        var powerSource = runtime.PowerSource;
        if (!gameRunning)
        {
            if (_gameRunning)
            {
                RestoreAll();
                Say(global::NovaisBoost.Core.Strings.T("legacy.4e43202a17175887"));
            }
            _gameRunning = false;
            _lastPowerSource = null;
            return;
        }
        if (!_gameRunning)
        {
            var game = samples.First(sample => policy.IsGame(sample.Name)).Name;
            Say(policy.MayTouchGame(game) ? global::NovaisBoost.Core.Strings.T("legacy.e13c09604cb316fc", ((object?)(game) ?? string.Empty))
                : global::NovaisBoost.Core.Strings.T("legacy.843887acea9fec17", ((object?)(game) ?? string.Empty)));
            SwitchPowerPlan(gameStarted: true);
            if (powerSource != PowerSource.Ac)
                Say(powerSource switch
                {
                    PowerSource.Battery => Strings.T("guardian.powerBattery"),
                    _ => Strings.T("guardian.powerUnknown")
                });
            if (policy.Settings.WifiScanOff && runtime.PauseWifi(log) > 0)
                Say(global::NovaisBoost.Core.Strings.T("legacy.9afde51329849874"));
        }
        else if (_lastPowerSource != powerSource)
        {
            SwitchPowerPlan(gameStarted: powerSource == PowerSource.Ac);
            Say(powerSource switch
            {
                PowerSource.Battery => Strings.T("guardian.powerBattery"),
                PowerSource.Ac => Strings.T("guardian.powerAc"),
                _ => Strings.T("guardian.powerUnknown")
            });
        }
        _gameRunning = true;
        _lastPowerSource = powerSource;
        var onBattery = powerSource == PowerSource.Battery;

        foreach (var change in policy.Plan(samples))
            WithProcess(change.Id, process =>
            {
                _changed.TryAdd(change.Id, (change.Name, process.Priority));
                process.Priority = ToClass(change.To);
                Say($"{change.Name}: {change.From} → {change.To} ({change.Reason}).");
            });

        var names = samples.ToDictionary(sample => sample.Id, sample => sample.Name);
        foreach (var id in policy.EfficiencyTargets(samples, onBattery).Where(id => !_efficiency.ContainsKey(id)))
            if (runtime.SetEfficiency(id, true))
                _efficiency[id] = names[id];

        var background = runtime.BackgroundSets();
        if (background.Count > 0)
        {
            foreach (var id in policy.CpuSetTargets(samples).Where(id => !_cpuSets.ContainsKey(id)))
                if (runtime.SetCpuSets(id, background))
                    _cpuSets[id] = names[id];
            foreach (var id in policy.StreamingCpuSetTargets(samples).Where(id => !_cpuSets.ContainsKey(id)))
                if (runtime.SetCpuSets(id, background))
                {
                    _cpuSets[id] = names[id];
                    Say(global::NovaisBoost.Core.Strings.T("legacy.85baccd78c133bdf", ((object?)(names[id]) ?? string.Empty)));
                }
        }
        var gameSets = runtime.GameSets();
        if (gameSets.Count > 0)
            foreach (var id in policy.GameCpuSetTargets(samples).Where(id => !_cpuSets.ContainsKey(id)))
                if (runtime.SetCpuSets(id, gameSets))
                {
                    _cpuSets[id] = names[id];
                    Say(global::NovaisBoost.Core.Strings.T("legacy.c4beb2544592bb41", ((object?)(names[id]) ?? string.Empty)));
                }

        var now = DateTimeOffset.Now;
        var memory = Memory();
        _measurements ??= new TelemetrySession(MetricCatalog.LoadEmbedded(), now, capacity: 60);
        var backgroundProcesses = samples.Where(sample => !policy.IsGame(sample.Name)).ToArray();
        _measurements.Record(ExistingMetrics.Number("SY-05", now, samples.Count, "Guardian process inventory"));
        _measurements.Record(ExistingMetrics.Number("SY-06", now, backgroundProcesses.Length, "Guardian process inventory (outside known games)"));
        _measurements.Record(ExistingMetrics.Number("SY-10", now, backgroundProcesses.Sum(sample => sample.CpuPercent), "Guardian process CPU deltas"));
        _measurements.Record(ExistingMetrics.Number("SY-11", now, backgroundProcesses.Sum(sample => sample.WorkingSetBytes), "Guardian process working sets"));
        _measurements.Record(ExistingMetrics.Number("RM-21", now, memory.Lists?.StandbyBytes, "NtQuerySystemInformation SystemMemoryListInformation"));
        CheckStandby(memory.Lists, now);
        CheckAlerts(memory.UsedPercent, now);
    }

    private (double? UsedPercent, MemoryStats? Lists) Memory()
    {
        double? usedPercent = null;
        try { usedPercent = runtime.MemoryUsedPercent(); }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or OverflowException) { }
        try { return (usedPercent, runtime.ReadMemoryLists()); }
        catch (Exception error) when (error is InvalidOperationException or OverflowException)
        {
            if (!_warnedMemoryLists)
            {
                _warnedMemoryLists = true;
                log.Warning(Strings.T("memory.guardianListsError", error.Message));
            }
            return (usedPercent, null);
        }
    }

    private void CheckStandby(MemoryStats? lists, DateTimeOffset now)
    {
        if (lists is { } stats && GuardianRules.ShouldPurgeStandby(policy.Settings, stats.FreeBytes, stats.StandbyBytes, _lastPurge, now))
        {
            _lastPurge = now;
            Say(runtime.PurgeStandby()
                ? $"Lista standby limpa (livre {Core.Diagnostics.Gb(stats.FreeBytes)}, standby {Core.Diagnostics.Gb(stats.StandbyBytes)})."
                : global::NovaisBoost.Core.Strings.T("legacy.cec266098ed5e719"));
        }
    }

    private void CheckAlerts(double? usedPercent, DateTimeOffset now)
    {
        if (now - _lastAlert < TimeSpan.FromMinutes(5))
            return;
        var alerts = GuardianRules.Alerts(usedPercent, runtime.ReadVramPercent()).ToList();
        alerts.AddRange(_leaks.Record(now, Sample(includeCpu: false))
            .Select(name => global::NovaisBoost.Core.Strings.T("legacy.6348c3c043a5413a", ((object?)(name) ?? string.Empty))));
        foreach (var alert in alerts)
        {
            _lastAlert = now;
            log.Warning($"Guardian: alerta: {alert}");
            runtime.Notify(alert, log);
            if (echo)
                AnsiConsole.MarkupLine($"[bold yellow]⚠ {Markup.Escape(alert)}[/]");
        }
    }

    private void SwitchPowerPlan(bool gameStarted)
    {
        if (gameStarted)
        {
            if (runtime.PowerSource != PowerSource.Ac)
                return;
            if (!GuardianRules.UseGamePowerPlan(policy.Settings, true, runtime.DualCcdX3d, runtime.HasNovaisPlan(),
                    runtime.PowerSource == PowerSource.Battery) ||
                !runtime.CanUseDesktopPlan)
                return;
            _previousPlan = runtime.ActivePlan();
            if (_previousPlan != PowerPlans.Novais && runtime.ActivatePlan(PowerPlans.Novais))
                Say(global::NovaisBoost.Core.Strings.T("legacy.e7847889e7262054"));
            else
                _previousPlan = null;
        }
        else if (_previousPlan is { } previous)
        {
            runtime.ActivatePlan(previous);
            _previousPlan = null;
            Say(global::NovaisBoost.Core.Strings.T("legacy.c99bfa58a0550dde"));
        }
    }

    private List<ProcessSample> Sample(bool includeCpu = true)
    {
        var now = DateTime.UtcNow;
        var elapsed = Math.Max((now - _lastSample).TotalMilliseconds, 1) * Environment.ProcessorCount;
        if (includeCpu)
            _lastSample = now;
        var samples = new List<ProcessSample>();
        var seen = new HashSet<int>();
        foreach (var process in runtime.Processes())
        {
            using (process)
            {
                try
                {
                    var percent = 0d;
                    if (includeCpu)
                    {
                        var cpu = process.CpuTime;
                        percent = _cpu.TryGetValue(process.Id, out var previous) ? (cpu - previous).TotalMilliseconds / elapsed * 100 : 0;
                        _cpu[process.Id] = cpu;
                        seen.Add(process.Id);
                    }
                    samples.Add(new ProcessSample(process.Id, process.Name, ToLevel(process.Priority), percent, process.WorkingSetBytes));
                }
                catch (Exception error) when (error is InvalidOperationException or System.ComponentModel.Win32Exception or NotSupportedException)
                {
                    // Access denied (protected/system process) or already exited.
                }
            }
        }
        if (includeCpu)
            foreach (var gone in _cpu.Keys.Where(id => !seen.Contains(id)).ToArray())
                _cpu.Remove(gone);
        return samples;
    }

    private void RestoreAll()
    {
        foreach (var (id, (name, original)) in _changed)
            WithProcess(id, process =>
            {
                if (string.Equals(process.Name, name, StringComparison.OrdinalIgnoreCase))
                    process.Priority = original;
            });
        foreach (var id in _efficiency.Keys)
            runtime.SetEfficiency(id, false);
        foreach (var id in _cpuSets.Keys)
            runtime.SetCpuSets(id, []);
        _changed.Clear();
        _efficiency.Clear();
        _cpuSets.Clear();
        SwitchPowerPlan(gameStarted: false);
        runtime.ResumeWifi(log);
    }

    private void WithProcess(int id, Action<IGuardianProcess> action)
    {
        try
        {
            using var process = runtime.OpenProcess(id);
            action(process);
        }
        catch (Exception error) when (error is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
        {
            // Exited meanwhile or protected; nothing to do.
        }
    }

    private void Say(string message)
    {
        log.Info($"Guardian: {message}");
        if (echo)
            AnsiConsole.MarkupLine($"[grey]{DateTime.Now:HH:mm:ss}[/] {Markup.Escape(message)}");
    }

    private static PriorityLevel ToLevel(ProcessPriorityClass priority) => priority switch
    {
        ProcessPriorityClass.Idle => PriorityLevel.Idle,
        ProcessPriorityClass.BelowNormal => PriorityLevel.BelowNormal,
        ProcessPriorityClass.AboveNormal => PriorityLevel.AboveNormal,
        ProcessPriorityClass.High or ProcessPriorityClass.RealTime => PriorityLevel.High,
        _ => PriorityLevel.Normal
    };

    private static ProcessPriorityClass ToClass(PriorityLevel level) => level switch
    {
        PriorityLevel.Idle => ProcessPriorityClass.Idle,
        PriorityLevel.BelowNormal => ProcessPriorityClass.BelowNormal,
        PriorityLevel.AboveNormal => ProcessPriorityClass.AboveNormal,
        PriorityLevel.High => ProcessPriorityClass.High,
        _ => ProcessPriorityClass.Normal
    };
}

internal sealed record StartupEntry(string Name, string Command, string Source, RegistryHiveName Hive, string ApprovedKey, bool Enabled);

/// <summary>Programs started with Windows, read the same way Task Manager does (Run keys, Startup folders, StartupApproved).</summary>
internal static class StartupApps
{
    private static readonly RegistryValue DisabledStartup = RegistryValue.From(RegistryValueType.Binary, new[] { 3, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 });

    private const string Approved = @"Software\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

    public static IReadOnlyList<StartupEntry> List()
    {
        var entries = new List<StartupEntry>();
        void FromRun(RegistryKey root, RegistryHiveName hive, string path, string approved)
        {
            using var key = root.OpenSubKey(path);
            if (key is null)
                return;
            foreach (var name in key.GetValueNames().Where(name => name.Length > 0))
                entries.Add(new StartupEntry(name, key.GetValue(name)?.ToString() ?? "", hive == RegistryHiveName.CurrentUser ? "Usuário" : global::NovaisBoost.Core.Strings.T("legacy.73728eb781f13d69"),
                    hive, Approved + approved, IsEnabled(root, Approved + approved, name)));
        }

        FromRun(Registry.CurrentUser, RegistryHiveName.CurrentUser, @"Software\Microsoft\Windows\CurrentVersion\Run", "Run");
        FromRun(Registry.LocalMachine, RegistryHiveName.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Run", "Run");
        FromRun(Registry.LocalMachine, RegistryHiveName.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Run", "Run32");

        foreach (var (folder, hive, root) in new[]
        {
            (Environment.GetFolderPath(Environment.SpecialFolder.Startup), RegistryHiveName.CurrentUser, Registry.CurrentUser),
            (Environment.GetFolderPath(Environment.SpecialFolder.CommonStartup), RegistryHiveName.LocalMachine, Registry.LocalMachine)
        })
        {
            if (!Directory.Exists(folder))
                continue;
            foreach (var file in Directory.EnumerateFiles(folder).Where(file => !file.EndsWith("desktop.ini", StringComparison.OrdinalIgnoreCase)))
                entries.Add(new StartupEntry(Path.GetFileName(file), file, global::NovaisBoost.Core.Strings.T("legacy.7e0c6fd8883f7e91"), hive, Approved + "StartupFolder",
                    IsEnabled(root, Approved + "StartupFolder", Path.GetFileName(file))));
        }
        return entries;
    }

    /// <summary>The same "disabled" marker Task Manager writes: first byte 3 in a 12-byte value.</summary>
    public static TweakDefinition DisableTweak(IReadOnlyList<StartupEntry> entries) => new(
        "startup-disable", global::NovaisBoost.Core.Strings.T("legacy.5e9f19b9877baa9d"),
        global::NovaisBoost.Core.Strings.T("legacy.fc5be47dc6694cda", ((object?)(string.Join(", ", entries.Select(entry => entry.Name))) ?? string.Empty)),
        "Inicialização", TweakLevel.Safe, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.4a6f7822245a36d8"), false, new TweakCompatibility([], []),
        entries.Select(entry => (TweakAction)new RegistryAction(entry.Hive, entry.ApprovedKey, entry.Name, RegistryOperation.Set,
            DisabledStartup)).ToArray());

    private static bool IsEnabled(RegistryKey root, string path, string name)
    {
        using var key = root.OpenSubKey(path);
        return key?.GetValue(name) is not byte[] { Length: > 0 } data || (data[0] & 1) == 0;
    }
}
