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
        new PowerPlanAction(TestPlan, "sample-plan", TestTarget, [new(TestTarget, TestTarget, 1, 2)])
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
