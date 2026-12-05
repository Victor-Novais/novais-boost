using System.Text;
using System.Text.Json.Nodes;
using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed partial class TweakEngineTests
{
    private static readonly Guid TestPlan = new("641aab59-85b0-4cfe-82e9-85797fa98329");
    private static readonly Guid TestTarget = new("927b5753-8abc-40ef-8ea5-3ea5fbef1f67");

    public enum RevertInterruption { BeforeBackup, DuringWrites, AfterWrites }

    private static readonly TweakAction[] RevertActions =
    [
        RegistrySet("target"),
        new ServiceAction("sample-service", ServiceStartup.Automatic),
        new PowerAction(TestPlan),
        new ScheduledTaskAction("sample-task", TaskSetting.Disabled),
        new NvidiaSettingAction(42, "sample-setting", 1),
        new DnsAction(TestTarget, "sample-network", ["192.0.2.1"]),
        new BcdAction("useplatformclock", null),
        new PagefileAction(true),
        new TcpGlobalAction("rss", "disabled"),
        new ConfigFileAction("sample.ini", ConfigFormat.Ini, "Video", "fps", "240", []),
        new NvidiaProfileAction("sample.exe", 42, "sample-setting", 1),
        new AmdSettingAction("AntiLag", true),
        new DefenderExclusionAction(@"C:\sample"),
        new AppxPackageAction("sample-package", "sample-store-id"),
        new SystemFeatureAction(SystemFeature.Hibernation, true),
        new DirectXSettingAction("SwapEffectUpgradeEnable", "1"),
        new DeviceAction("sample-device", "sample-device", false),
        new DisplayRefreshMaxAction(),
        new PowerPlanAction(TestPlan, "sample-plan", TestTarget, [new(TestTarget, TestTarget, 1, 2)]),
        new ShaderCacheAction()
    ];

    public static TheoryData<string, RevertInterruption> RevertScenarios
    {
        get
        {
            var cases = new TheoryData<string, RevertInterruption>();
            foreach (var action in RevertActions)
                foreach (var point in Enum.GetValues<RevertInterruption>())
                    cases.Add(action.GetType().Name, point);
            return cases;
        }
    }

    [Fact]
    public void EveryActionTypeHasARevertInterruptionScenario()
    {
        var action = typeof(TweakAction);
        var types = action.Assembly.GetTypes().Where(type => !type.IsAbstract && type.IsSubclassOf(action));
        Assert.Equal(types.Select(type => type.Name).Order(StringComparer.Ordinal),
            RevertActions.Select(example => example.GetType().Name).Order(StringComparer.Ordinal));
    }

    [Theory]
    [InlineData("version", "999")]
    [InlineData("owner", "\"someone-else\"")]
    [InlineData("restorePointNumber", "-1")]
    [InlineData("restorePointNumber", "0")]
    [InlineData("tweaks", "null")]
    [InlineData("tweaks", "[]")]
    [InlineData("id", "\"\"")]
    [InlineData("tweaks", """[{"id":"recorded","settings":[]}]""")]
    public void RevertRejectsAnInvalidSnapshotBeforeAnyWrite(string property, string value)
    {
        var action = RegistrySet("target");
        _windows.Seed(action, RegistryValue.From(RegistryValueType.Dword, 88));
        Engine.Apply(Tweak("recorded", action), dryRun: false);
        var state = Assert.IsType<SnapshotInfo>(Snapshots.GetActive());
        var backup = JsonNode.Parse(File.ReadAllText(state.Path))!.AsObject();
        var target = property == "id" ? backup["tweaks"]![0]!.AsObject() : backup;
        target[property] = JsonNode.Parse(value);
        File.WriteAllText(state.Path, backup.ToJsonString());

        var error = Assert.Throws<InvalidDataException>(() => Engine.RevertAll(dryRun: false));
        Assert.Contains(state.Path, error.Message, StringComparison.Ordinal);
        Assert.Equal(1, _windows.Writes);
        Assert.Equal(1, _points.Requests);
    }

    [Fact]
    public void RevertRejectsTwoActiveSnapshotsAndIgnoresAnUnfinishedStateFile()
    {
        var action = RegistrySet("target");
        _windows.Seed(action, RegistryValue.From(RegistryValueType.Dword, 88));
        Engine.Apply(Tweak("recorded", action), dryRun: false);
        var state = Assert.IsType<SnapshotInfo>(Snapshots.GetActive());
        var directory = Directory.CreateDirectory(Path.Combine(_directory, "backups", $"20260101-{Owner}-interrupted"));
        Assert.Equal(state.Path, Snapshots.GetActive()?.Path);
        File.Copy(state.Path, Path.Combine(directory.FullName, "state.json"));
        Assert.Contains("mais de um backup ativo", Assert.Throws<InvalidDataException>(() => Engine.RevertAll(dryRun: false)).Message,
            StringComparison.Ordinal);
        Assert.Equal(1, _windows.Writes);
    }

    [Fact]
    public void ReviewAndRevertLogTheTargetsAndPersistThePreRevertState()
    {
        var action = RegistrySet("target");
        _windows.Seed(action, RegistryValue.From(RegistryValueType.Dword, 11));
        var tweak = Tweak("audit", action);
        var preview = Assert.Single(Engine.Apply(tweak));
        Assert.Contains("Simulação de aplicação: audit.", _log.Messages);
        Assert.Contains("Detecção de audit: 1 alteração(ões).", _log.Messages);
        Engine.Apply(tweak, dryRun: false, reviewedChanges: [preview]);
        var path = Assert.IsType<SnapshotInfo>(Snapshots.GetActive()).Path;
        Assert.Contains("Ponto de restauração criado: 42.", _log.Messages);
        Assert.Contains($"Backup gravado em {path}.", _log.Messages);
        Assert.Contains($"Alteração em {preview.Target} → Dword 0.", _log.Messages);
        Assert.Contains("Ajuste aplicado: audit.", _log.Messages);
        Assert.Empty(Engine.Apply(tweak, dryRun: false));
        Assert.Contains("O ajuste audit já está aplicado.", _log.Messages);
        var reverse = Assert.Single(Engine.Revert(tweak.Id));
        Assert.Contains("Simulação de reversão: audit.", _log.Messages);
        Assert.Contains("Dword 11", reverse.Expected);
        Engine.Revert(tweak.Id, dryRun: false);
        var folder = new DirectoryInfo(Path.GetDirectoryName(path)!);
        var snapshot = Assert.Single(folder.GetFiles("pre-revert-*.json"));
        var data = JsonNode.Parse(File.ReadAllText(snapshot.FullName))!;
        Assert.Equal("pre-revert", data["tweaks"]![0]!["id"]!.GetValue<string>());
        Assert.False(data["pending"]!.GetValue<bool>());
        Assert.True(data["closed"]!.GetValue<bool>());
        Assert.Contains("Ponto de restauração existente verificado: 42.", _log.Messages);
        Assert.Contains($"Estado anterior à reversão gravado em {snapshot.FullName}.", _log.Messages);
        Assert.Contains("Reversão concluída: audit.", _log.Messages);
        Assert.False(folder.EnumerateFiles("*.tmp").Any());
    }

    [Fact]
    public void EngineRejectsAnUnconfirmedRestorePointAndNeverWritesOrBacksUp()
    {
        var tweak = Tweak("point-required", RegistrySet("target"));
        _points.SequenceNumber = 0;
        var error = Assert.Throws<InvalidOperationException>(() => Engine.Apply(tweak, dryRun: false));
        Assert.Contains("não confirmou um ponto de restauração", error.Message);
        Assert.Equal(0, _windows.Writes);
        Assert.Null(Snapshots.GetActive());
    }

    [Fact]
    public void EngineSurfacesAnUnverifiedWriteAndPreservesTheBackupForAnUnverifiedRevert()
    {
        var action = RegistrySet("target");
        _windows.Seed(action, RegistryValue.From(RegistryValueType.Dword, 11));
        var tweak = Tweak("verify", action);
        _windows.IgnoreRegistryWrites = true;
        var error = Assert.Throws<InvalidOperationException>(() => Engine.Apply(tweak, dryRun: false));
        Assert.Contains("não confirmou o estado esperado", error.Message);
        Assert.Contains($"Falha ao aplicar verify: {error.Message}", _log.Messages);
        Assert.Contains("O estado anterior a verify foi restaurado.", _log.Messages);
        Assert.Null(Snapshots.GetActive());

        _windows.IgnoreRegistryWrites = false;
        Engine.Apply(tweak, dryRun: false);
        _windows.IgnoreRegistryWrites = true;
        error = Assert.Throws<InvalidOperationException>(() => Engine.RevertAll(dryRun: false));
        Assert.Contains("não confirmou o estado esperado", error.Message);
        Assert.True(Assert.IsType<SnapshotInfo>(Snapshots.GetActive()).Pending);
        var next = Tweak("blocked", RegistrySet("another"));
        Assert.Contains("Reverter tudo", Assert.Throws<InvalidOperationException>(() => Engine.Apply(next, dryRun: false)).Message);
        _windows.IgnoreRegistryWrites = false;
        Assert.Single(Engine.RevertAll(dryRun: false));
        Assert.Contains("Reversão concluída: tudo.", _log.Messages);
        Assert.Null(Snapshots.GetActive());
    }

    [Fact]
    public void ApplyBatchReportsProgressAndRejectsAnUnreviewedEntry()
    {
        var ready = Tweak("ok", RegistrySet("ready"));
        var notReviewed = Tweak("pending", RegistrySet("pending"));
        var called = new List<string>();
        var engine = Engine;
        var results = engine.ApplyBatch([ready, notReviewed],
            new Dictionary<string, IReadOnlyList<SettingChange>> { [ready.Id] = engine.Detect(ready) },
            tweak => called.Add(tweak.Id));
        Assert.Equal(["ok", "pending"], called);
        Assert.Equal("Ajuste não revisado.", results[1].Error);
        Assert.Contains("Lote: pending não aplicado: Ajuste não revisado.", _log.Messages);
        Assert.Equal(1, _points.Requests);
        engine.Apply(Tweak("outside-batch", RegistrySet("later")), dryRun: false);
        Assert.Equal(2, _points.Requests);
    }

    [Theory]
    [MemberData(nameof(RevertScenarios))]
    public void RevertAllResumesForEveryAction(string actionType, RevertInterruption point)
    {
        var action = RevertActions.Single(example => example.GetType().Name == actionType);
        var sentinel = RegistrySet("first");
        var previous = RegistryValue.From(RegistryValueType.Dword, 1);
        _windows.Seed(sentinel, previous);
        _windows.Seed(RegistrySet("target"), previous);
        _windows.Services["sample-service"] = ServiceStartup.Manual;
        _windows.Tasks["sample-task"] = true;
        _windows.Bcd["useplatformclock"] = "yes";
        _windows.Pagefile = new PagefileState(false, []);
        _windows.Files["sample.ini"] = Encoding.UTF8.GetBytes("[Video]\r\nfps = 120\r\nother=1\r\n");
        _windows.Packages.Add("sample-package");
        _windows.Features[SystemFeature.Hibernation] = false;
        _windows.Devices["sample-device"] = true;
        if (action is ShaderCacheAction)
            _windows.ShaderCache = new([new ShaderCacheDirectoryState(
                @"C:\Users\test\AppData\Local\D3DSCache", 1, 1024,
                DateTime.UnixEpoch, DateTime.UnixEpoch.AddHours(1))], false);
        var tweak = Tweak("interrupted-revert", sentinel, action);
        var original = Engine.Detect(tweak).ToArray();
        Assert.Equal(2, original.Length);
        Engine.Apply(tweak, dryRun: false, reviewedChanges: original);
        Assert.Empty(Engine.Detect(tweak));

        var writes = _windows.Writes;
        var stopped = new IOException("Simulated interruption before the transaction is committed.");
        switch (point)
        {
            case RevertInterruption.BeforeBackup:
                _points.Failure = stopped;
                break;
            case RevertInterruption.DuringWrites:
                _windows.BeforeWrite = () =>
                {
                    if (_windows.Writes == writes + 1)
                        throw stopped;
                };
                break;
            case RevertInterruption.AfterWrites:
                _windows.BeforeRegistryRead = entry =>
                {
                    if (entry.ValueName == sentinel.ValueName && _windows.Writes == writes + 2)
                        throw stopped;
                };
                break;
        }
        Assert.Same(stopped, Assert.Throws<IOException>(() => Engine.RevertAll(dryRun: false)));

        _points.Failure = null;
        _windows.BeforeWrite = null;
        _windows.BeforeRegistryRead = null;
        Assert.Equal(writes + (int)point, _windows.Writes);
        Assert.Equal(point != RevertInterruption.BeforeBackup, Assert.IsType<SnapshotInfo>(Snapshots.GetActive()).Pending);
        Assert.Equal(original.Skip(original.Length - (int)point).Select(change => change.Target).Order(StringComparer.Ordinal),
            Engine.Detect(tweak).Select(change => change.Target).Order(StringComparer.Ordinal));
        Assert.Equal(2 - (int)point, Engine.RevertAll(dryRun: false).Count);
        Assert.Equal(writes + 2, _windows.Writes);
        Assert.Equal(original, Engine.Detect(tweak).ToArray());
        Assert.Null(Snapshots.GetActive());
    }
}
