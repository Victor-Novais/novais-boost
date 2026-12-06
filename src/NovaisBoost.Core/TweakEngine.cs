using System.Runtime.ExceptionServices;

namespace NovaisBoost.Core;

public sealed record SettingChange(string Target, string Current, string Expected);

public sealed record BatchResult(
    TweakDefinition Tweak,
    IReadOnlyList<SettingChange> Changes,
    string? Error,
    TweakOutcome? Outcome = null);

/// <param name="compatibility">Returns null when the hardware requirements are met, or the reason they are not.</param>
public sealed class TweakEngine(
    IRegistry registry, IServiceController services, IPowerConfig power,
    SnapshotManager snapshots, IActionLog log,
    IScheduledTasks? tasks = null, IPowerPlans? plans = null,
    Func<TweakCompatibility, string?>? compatibility = null,
    INvidiaSettings? nvidia = null, IDnsSettings? dns = null,
    IBcdStore? bcd = null, IPagefile? pagefile = null, ITcpSettings? tcp = null, IConfigFiles? configs = null,
    INvidiaProfiles? nvidiaProfiles = null, IAmdSettings? amd = null, IDefenderExclusions? defender = null,
    IAppxPackages? appx = null, ISystemFeatures? features = null, IDirectXSettings? directx = null, IDevices? devices = null,
    Func<TweakDefinition, string?>? optimizationPolicy = null,
    IDisplayModeSettings? displayModes = null, IShaderCaches? shaderCaches = null)
{
    private RestorePoint? _batchPoint;
    private bool _inBatch;

    /// <summary>
    /// Applies reviewed tweaks one by one under a single restore point. A failed tweak is rolled back
    /// and reported; the others continue. Stops only when recovery itself fails or protection is off.
    /// </summary>
    public IReadOnlyList<BatchResult> ApplyBatch(IReadOnlyList<TweakDefinition> batch,
        IReadOnlyDictionary<string, IReadOnlyList<SettingChange>> reviewed, Action<TweakDefinition>? progress = null)
    {
        var results = new List<BatchResult>();
        _inBatch = true;
        try
        {
            foreach (var tweak in batch)
            {
                progress?.Invoke(tweak);
                try
                {
                    var applied = ApplyWithOutcome(tweak,
                        reviewed.TryGetValue(tweak.Id, out var preview) ? preview : throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.e244797226222ae1")));
                    if (applied.Failure is { } failure)
                    {
                        log.Warning($"Lote: {tweak.Id} não aplicado: {failure.Message}");
                        results.Add(new BatchResult(tweak, [], failure.Message, applied.Outcome));
                    }
                    else
                    {
                        results.Add(new BatchResult(tweak, applied.Changes, null, applied.Outcome));
                    }
                }
                catch (Exception error) when (error is not (AggregateException or SystemProtectionDisabledException or OutOfMemoryException))
                {
                    log.Warning($"Lote: {tweak.Id} não aplicado: {error.Message}");
                    results.Add(new BatchResult(tweak, [], error.Message,
                        new TweakOutcome(tweak.Id, TweakOutcomeStatus.Failed, Error: error.Message)));
                }
            }
        }
        finally
        {
            _inBatch = false;
            _batchPoint = null;
        }
        return results;
    }

    /// <summary>Null when the tweak can run on this PC; otherwise the reason it cannot.</summary>
    /// <remarks>"compat.antiCheat" does not block: it becomes a warning at review (<see cref="Compatibility.AntiCheatWarning"/>).</remarks>
    public string? CheckCompatibility(TweakDefinition tweak)
    {
        if (optimizationPolicy?.Invoke(tweak) is { } blocked)
            return blocked;
        if (tweak.Compat.IsUnrestricted)
            return null;
        return compatibility is null ? global::NovaisBoost.Core.Strings.T("legacy.b6b6a3e7d5b00334") : compatibility(tweak.Compat);
    }
    public IReadOnlyList<SettingChange> Detect(TweakDefinition tweak)
    {
        var changes = Describe(Plan(tweak));
        log.Info($"Detecção de {tweak.Id}: {changes.Length} alteração(ões).");
        return changes;
    }

    public IReadOnlyList<SettingChange> Apply(TweakDefinition tweak, bool dryRun = true,
        IReadOnlyList<SettingChange>? reviewedChanges = null)
    {
        if (dryRun)
        {
            log.Info($"Simulação de aplicação: {tweak.Id}.");
            return Detect(tweak);
        }

        var result = ApplyWithOutcome(tweak, reviewedChanges);
        if (result.Failure is { } failure)
            ExceptionDispatchInfo.Capture(failure).Throw();
        return result.Changes;
    }

    public TweakApplyResult ApplyWithOutcome(TweakDefinition tweak,
        IReadOnlyList<SettingChange>? reviewedChanges = null)
    {
        using var lease = snapshots.Acquire();
        var active = snapshots.ReadActive();
        if (active?.State.Pending == true)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.c85cf55b67df3210"));
        if (CheckCompatibility(tweak) is { } reason)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.7a5b3a2ccb05ae6a", reason));

        var plan = Plan(tweak);
        var changes = Describe(plan);
        EnsureReviewed(changes, reviewedChanges);
        if (plan.Length == 0)
        {
            log.Info($"O ajuste {tweak.Id} já está aplicado.");
            return new(new TweakOutcome(tweak.Id, TweakOutcomeStatus.AlreadySet), []);
        }

        var point = _batchPoint ?? snapshots.EnsureRestorePoint();
        if (_inBatch)
            _batchPoint = point;
        plan = Plan(tweak);
        changes = Describe(plan);
        EnsureReviewed(changes, reviewedChanges);
        if (plan.Length == 0)
            return new(new TweakOutcome(tweak.Id, TweakOutcomeStatus.AlreadySet), []);

        EnsureNotInUse(plan.Select(change => change.Action));
        var backup = new TweakBackup(tweak.Id, plan.Select(change => new SettingBackup(change.Action, change.Current)).ToArray());
        var file = snapshots.Begin(active, backup, point);
        TweakValueOutcome[] values = [];
        try
        {
            foreach (var change in plan)
            {
                if (change.Action is DisplayRefreshMaxAction && change.Current is DisplayModeState previous &&
                    change.Expected is DisplayModeState target)
                {
                    log.Info($"Alteração em {change.Action.Target} → {target.Display}; reversão automática em 15 s até confirmação.");
                    if (!Require(displayModes).ApplyWithRollback(previous, target, TimeSpan.FromSeconds(15)))
                        throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("display.refresh_max.timeout"));
                }
                else
                    Write(change.Action, change.Expected);
            }
            values = CaptureValues(plan);
            if (values.FirstOrDefault(value => value.Verified != true) is { } mismatch)
                throw new InvalidOperationException(mismatch.Error ??
                    global::NovaisBoost.Core.Strings.T("legacy.7dd358b822f2647a", mismatch.Target));
        }
        catch (Exception error)
        {
            if (values.Length != plan.Length)
                values = CaptureValues(plan);
            log.Error($"Falha ao aplicar {tweak.Id}: {error.Message}");
            try
            {
                Restore(backup.Settings.Reverse());
                snapshots.Save(active ?? (file with { State = file.State with { Pending = false, Closed = true } }));
                log.Warning($"O estado anterior a {tweak.Id} foi restaurado.");
            }
            catch (Exception rollbackError)
            {
                var aggregate = new AggregateException(global::NovaisBoost.Core.Strings.T("legacy.8c81d0d75724307b"),
                    error, rollbackError);
                return new(new TweakOutcome(tweak.Id, TweakOutcomeStatus.Failed, Values: values,
                    Error: aggregate.Message), changes, aggregate);
            }
            return new(new TweakOutcome(tweak.Id, TweakOutcomeStatus.Failed, Values: values,
                Error: error.Message), changes, error);
        }

        snapshots.Save(file with { State = file.State with { Pending = false } });
        log.Info($"Ajuste aplicado: {tweak.Id}.");
        return new(new TweakOutcome(tweak.Id, TweakOutcomeStatus.AppliedVerified, Values: values), changes);
    }

    private TweakValueOutcome[] CaptureValues(IEnumerable<PlannedChange> plan) => plan.Select(change =>
    {
        try
        {
            var after = Read(change.Action);
            var verified = after.Matches(change.Expected);
            return new TweakValueOutcome(change.Action.Target, change.Current.Display, change.Expected.Display,
                after.Display, verified);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return new TweakValueOutcome(change.Action.Target, change.Current.Display, change.Expected.Display,
                null, null, TweakOutcomeReason.Unreadable, error.Message);
        }
    }).ToArray();

    public IReadOnlyList<SettingChange> Revert(string tweakId, bool dryRun = true) =>
        RevertInternal([tweakId], dryRun, null);

    /// <summary>
    /// Reverts a group of tweaks (e.g. the group of an A/B test) that are the most recent entries of the active backup.
    /// Ids not in the backup are ignored (they had nothing to change). Fails if a tweak applied later sits on top of them.
    /// </summary>
    public IReadOnlyList<SettingChange> RevertLatest(IReadOnlyCollection<string> tweakIds, bool dryRun = true,
        IReadOnlyList<SettingChange>? reviewedChanges = null) =>
        RevertInternal(tweakIds, dryRun, reviewedChanges);

    public IReadOnlyList<SettingChange> RevertAll(bool dryRun = true, IReadOnlyList<SettingChange>? reviewedChanges = null) =>
        RevertInternal(null, dryRun, reviewedChanges);

    private SettingChange[] RevertInternal(IReadOnlyCollection<string>? tweakIds, bool dryRun, IReadOnlyList<SettingChange>? reviewedChanges)
    {
        using var lease = dryRun ? null : snapshots.Acquire();
        var file = snapshots.ReadActive();
        if (file is null)
        {
            EnsureReviewed([], reviewedChanges);
            return [];
        }

        var tweaks = file.State.Tweaks;
        var count = tweaks.Length;
        if (tweakIds is not null)
        {
            var ids = tweakIds.ToHashSet(StringComparer.Ordinal);
            if (tweaks.All(tweak => !ids.Contains(tweak.Id)))
            {
                EnsureReviewed([], reviewedChanges);
                return [];
            }
            // The consecutive most recent entries that belong to the group.
            count = 0;
            while (count < tweaks.Length && ids.Contains(tweaks[^(count + 1)].Id))
                count++;
            if (count == 0)
                throw new InvalidOperationException(ids.Count == 1
                    ? global::NovaisBoost.Core.Strings.T("legacy.0fdb85f576cf86e3")
                    : global::NovaisBoost.Core.Strings.T("legacy.1789f04e25a98d9a"));
        }

        var selected = tweaks[^count..];
        // The first capture of a target contains its state before this batch.
        var original = selected.SelectMany(tweak => tweak.Settings)
            .DistinctBy(entry => entry.Action.Identity, StringComparer.OrdinalIgnoreCase).ToArray();
        // A key first seen absent must end absent, keeping how many ancestors were created with it.
        var absentKeys = original.Where(entry => entry.Action is RegistryAction)
            .GroupBy(entry => ((RegistryAction)entry.Action).Key, StringComparer.OrdinalIgnoreCase)
            .Where(group => group.First().Before is RegistryState { KeyExists: false })
            .ToDictionary(group => group.Key, group => (RegistryState)group.First().Before, StringComparer.OrdinalIgnoreCase);
        for (var index = 0; index < original.Length; index++)
        {
            var entry = original[index];
            if (entry.Action is RegistryAction registryEntry && absentKeys.TryGetValue(registryEntry.Key, out var absent) &&
                entry.Before is RegistryState { Value: null })
                original[index] = entry with { Before = absent };
        }
        var (current, changes) = PreviewRevert(original);
        EnsureReviewed(changes, reviewedChanges);
        if (dryRun)
        {
            log.Info($"Simulação de reversão: {Label(tweakIds)}.");
            return changes;
        }

        if (changes.Length > 0)
        {
            var point = snapshots.EnsureRestorePoint();
            (current, changes) = PreviewRevert(original);
            EnsureReviewed(changes, reviewedChanges);
            if (changes.Length > 0)
            {
                EnsureNotInUse(original.Select(entry => entry.Action));
                snapshots.SavePreRevert(file, current, point);
                snapshots.Save(file with { State = file.State with { Pending = true } });
                Restore(original.Reverse());
            }
        }

        var state = file.State with { Closed = selected.Length == tweaks.Length, Pending = false };
        if (!state.Closed)
            state = state with { Tweaks = tweaks[..^count] };
        snapshots.Save(file with { State = state });
        log.Info($"Reversão concluída: {Label(tweakIds)}.");
        return changes;
    }

    /// <summary>Game files are only touched with the game closed: it rewrites its settings when it exits.</summary>
    private void EnsureNotInUse(IEnumerable<TweakAction> actions)
    {
        if (actions.OfType<ConfigFileAction>().FirstOrDefault(config => Require(configs).IsInUse(config)) is { } busy)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.2e0908fa8ec7c293", string.Join(", ", busy.LockedBy)));
    }

    private static string Label(IReadOnlyCollection<string>? tweakIds) => tweakIds is null ? "tudo" : string.Join(", ", tweakIds);

    private (SettingBackup[] Current, SettingChange[] Changes) PreviewRevert(SettingBackup[] original)
    {
        var current = original.Select(entry => new SettingBackup(entry.Action, Read(entry.Action))).ToArray();
        var plan = original.Zip(current, (before, now) => new PlannedChange(before.Action, now.Before, before.Before))
            .Where(change => change.Action is not RegistryAction registry || registry.MayRestore(change.Current))
            .Where(change => !change.Current.Matches(change.Expected)).ToArray();
        return (current, Describe(plan));
    }

    private PlannedChange[] Plan(TweakDefinition tweak) => tweak.Actions.Select(action =>
    {
        var before = Read(action);
        SettingState expected = action switch
        {
            RegistryAction { OnlyIfValueMissing: true } when before is not RegistryState { KeyExists: true, Value: null } => before,
            RegistryAction registryAction when before is RegistryState { Value: { } current } && registryAction.Accepts(current) => before,
            RegistryAction { Operation: RegistryOperation.Set, Expected: not null } set => new RegistryState(true, set.Expected),
            RegistryAction { Operation: RegistryOperation.Delete, Expected: null } when before is RegistryState state =>
                state with { Value = null, Native = null },
            // Not installed / not present on this Windows build: nothing to change.
            ServiceAction when before is ServiceState { Startup: null } => before,
            ServiceAction { Accept: { } accepted } when before is ServiceState { Startup: { } startup } && accepted.Contains(startup) => before,
            ServiceAction service => new ServiceState(service.Expected),
            PowerAction scheme => new PowerState(scheme.Expected),
            ScheduledTaskAction when before is TaskState { Exists: false } => before,
            ScheduledTaskAction task => new TaskState(true, task.Expected == TaskSetting.Enabled),
            PowerPlanAction powerPlan => new PowerPlanState(true, powerPlan.Settings),
            NvidiaSettingAction setting => new NvidiaSettingState(true, setting.Expected),
            DnsAction servers => new DnsState(servers.Servers),
            BcdAction { Accept: { } accepted } when before is BcdState { Value: { } value } &&
                accepted.Contains(value, StringComparer.OrdinalIgnoreCase) => before,
            BcdAction element => new BcdState(element.Expected),
            // A manual paging file that exists is the user's choice; only "no paging file at all" is repaired.
            PagefileAction when before is PagefileState { SystemManaged: false, Files.Length: > 0 } => before,
            PagefileAction setting => new PagefileState(setting.SystemManaged, []),
            TcpGlobalAction setting => new TcpState(setting.Expected),
            // Fail closed: never create a file or a key the game did not write itself.
            ConfigFileAction config when before is ConfigFileState { FileExists: false } =>
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.ae9e0d8628b79fd9", WindowsPath.GetFileName(config.Path))),
            ConfigFileAction config when before is ConfigFileState { Value: null } =>
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.c1986c0cb197f84b", config.Key, WindowsPath.GetFileName(config.Path))),
            ConfigFileAction config => new ConfigFileState(true, config.Value),
            NvidiaProfileAction profile => new NvidiaProfileState(true, true, profile.Expected),
            AmdSettingAction feature => new AmdSettingState(feature.Enabled),
            DefenderExclusionAction => new DefenderExclusionState(true),
            // An app that is not installed has nothing to remove.
            AppxPackageAction when before is AppxPackageState { Installed: false } => before,
            AppxPackageAction => new AppxPackageState(false),
            SystemFeatureAction when before is SystemFeatureState { Enabled: null } => before,
            SystemFeatureAction feature => new SystemFeatureState(feature.Enabled),
            DirectXSettingAction setting => new DirectXSettingState(setting.Value),
            DeviceAction when before is DeviceState { Enabled: null } => before,
            DeviceAction device => new DeviceState(device.Enabled),
            DisplayRefreshMaxAction display => Require(displayModes).ReadMaximum(display),
            ShaderCacheAction when before is ShaderCacheState { Directories.Length: 0, BackupPresent: false } => before,
            ShaderCacheAction => new ShaderCacheState([], true),
            _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.dd4ceb05a52e75b2"))
        };
        return new PlannedChange(action, before, expected);
    }).Where(change => !change.Current.Matches(change.Expected)).ToArray();

    private SettingState Read(TweakAction action) => action switch
    {
        RegistryAction entry => registry.Read(entry),
        ServiceAction service => new ServiceState(services.GetStartup(service.Name)),
        PowerAction => new PowerState(power.GetActiveScheme()),
        ScheduledTaskAction task => Require(tasks).Get(task.Path),
        PowerPlanAction powerPlan => Require(plans).Read(powerPlan),
        NvidiaSettingAction setting => Require(nvidia).Read(setting.SettingId),
        DnsAction servers => Require(dns).Read(servers),
        BcdAction element => Require(bcd).Read(element.Element),
        PagefileAction => Require(pagefile).Read(),
        TcpGlobalAction setting => Require(tcp).Read(setting.Setting),
        ConfigFileAction config => Require(configs).Read(config),
        NvidiaProfileAction profile => Require(nvidiaProfiles).Read(profile.Exe, profile.SettingId),
        AmdSettingAction feature => Require(amd).Read(feature.Feature),
        DefenderExclusionAction exclusion => new DefenderExclusionState(Require(defender).Contains(exclusion.Path)),
        AppxPackageAction package => new AppxPackageState(Require(appx).IsInstalled(package.Name)),
        SystemFeatureAction feature => new SystemFeatureState(Require(features).IsEnabled(feature.Feature)),
        DirectXSettingAction setting => new DirectXSettingState(Require(directx).Read(setting.Key)),
        DeviceAction device => new DeviceState(Require(devices).IsEnabled(device.InstanceId)),
        DisplayRefreshMaxAction display => Require(displayModes).ReadCurrent(display),
        ShaderCacheAction cache => Require(shaderCaches).Read(cache),
        _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.f533cb1df83307e7"))
    };

    private static T Require<T>(T? dependency) where T : class =>
        dependency ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.503ffbd4c08fba1b", typeof(T).Name));

    private void Write(TweakAction action, SettingState state)
    {
        log.Info($"Alteração em {action.Target} → {state.Display}.");
        switch (action, state)
        {
            case (RegistryAction entry, RegistryState value):
                registry.Write(entry, value);
                break;
            case (ServiceAction service, ServiceState { Startup: { } startup }):
                services.SetStartup(service.Name, startup);
                break;
            case (PowerAction, PowerState scheme):
                power.SetActiveScheme(scheme.Scheme);
                break;
            case (ScheduledTaskAction task, TaskState { Exists: true } taskState):
                Require(tasks).SetEnabled(task.Path, taskState.Enabled);
                break;
            case (PowerPlanAction powerPlan, PowerPlanState planState):
                Require(plans).Write(powerPlan, planState);
                break;
            case (NvidiaSettingAction setting, NvidiaSettingState settingState):
                Require(nvidia).Write(setting.SettingId, settingState);
                break;
            case (DnsAction servers, DnsState dnsState):
                Require(dns).Write(servers, dnsState);
                break;
            case (BcdAction element, BcdState bcdState):
                Require(bcd).Write(element.Element, bcdState);
                break;
            case (PagefileAction, PagefileState pagefileState):
                Require(pagefile).Write(pagefileState);
                break;
            case (TcpGlobalAction setting, TcpState tcpState):
                Require(tcp).Write(setting.Setting, tcpState);
                break;
            case (ConfigFileAction config, ConfigFileState configState):
                Require(configs).Write(config, configState);
                break;
            case (NvidiaProfileAction profile, NvidiaProfileState profileState):
                Require(nvidiaProfiles).Write(profile.Exe, profile.SettingId, profileState);
                break;
            case (AmdSettingAction feature, AmdSettingState featureState):
                Require(amd).Write(feature.Feature, featureState);
                break;
            case (DefenderExclusionAction exclusion, DefenderExclusionState exclusionState):
                Require(defender).Set(exclusion.Path, exclusionState.Excluded);
                break;
            case (AppxPackageAction package, AppxPackageState { Installed: true }):
                Require(appx).Install(package.Name, package.StoreId);
                break;
            case (AppxPackageAction package, AppxPackageState { Installed: false }):
                Require(appx).Remove(package.Name);
                break;
            case (SystemFeatureAction feature, SystemFeatureState { Enabled: { } enabled }):
                Require(features).Set(feature.Feature, enabled);
                break;
            case (DirectXSettingAction setting, DirectXSettingState directxState):
                Require(directx).Write(setting.Key, directxState.Value);
                break;
            case (DeviceAction device, DeviceState { Enabled: { } deviceEnabled }):
                Require(devices).SetEnabled(device.InstanceId, deviceEnabled);
                break;
            case (DisplayRefreshMaxAction, DisplayModeState mode):
                Require(displayModes).Write(mode);
                break;
            case (ShaderCacheAction cache, ShaderCacheState cacheState):
                Require(shaderCaches).Write(cache, cacheState);
                break;
            default:
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.baf4cdea8390c6dc"));
        }
    }

    private void Restore(IEnumerable<SettingBackup> settings)
    {
        foreach (var entry in settings)
        {
            var current = Read(entry.Action);
            if (entry.Action is RegistryAction registry && !registry.MayRestore(current))
                continue;
            if (!current.Matches(entry.Before))
                Write(entry.Action, entry.Before);
        }
        Verify(settings, restoring: true);
    }

    private void Verify(IEnumerable<SettingBackup> settings, bool restoring = false)
    {
        foreach (var entry in settings)
        {
            var current = Read(entry.Action);
            if (restoring && entry.Action is RegistryAction registry && !registry.MayRestore(current))
                continue;
            if (!current.Matches(entry.Before))
                throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.7dd358b822f2647a", entry.Action.Target));
        }
    }

    private static SettingChange[] Describe(PlannedChange[] plan) => plan.Select(change =>
        new SettingChange(change.Action.Target, change.Current.Display, change.Expected.Display)).ToArray();

    private static void EnsureReviewed(SettingChange[] changes, IReadOnlyList<SettingChange>? reviewed)
    {
        if (reviewed is not null && !changes.SequenceEqual(reviewed))
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.cbaa54f941238060"));
    }

    private sealed record PlannedChange(TweakAction Action, SettingState Current, SettingState Expected);
}
