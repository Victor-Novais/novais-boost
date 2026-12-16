using System.Diagnostics;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class GuardianRuntimeTests
{
    [Fact]
    public void GuardianRunsItsBackgroundWorkHookOnEachTick()
    {
        using var log = new MenuFixture();
        var runtime = new Runtime();
        var policy = new GuardianPolicy(new ProcessCatalog([]), []);
        var ticks = 0;
        var loops = 0;
        var guardian = new GuardianService(policy, log, echo: false, runtime, () => ticks++);

        guardian.RunWhile(() => loops < 3, _ => loops++);

        Assert.Equal(3, ticks);
    }

    [Fact]
    public void GuardianRestoresOnlyItsChangesAfterTheGameCloses()
    {
        using var log = new MenuFixture();
        var system = new Runtime();
        var game = new ProcessModel(10, "fixture-game");
        var background = new ProcessModel(20, "fixture-background");
        var obs = new ProcessModel(30, "obs64");
        var protectedProcess = new ProcessModel(40, "audiodg");
        var originalPlan = system.Plan;
        var policy = new GuardianPolicy(new ProcessCatalog([new(["obs64"], "OBS", ProcessCategory.Streaming, "fixture", false)]),
            [game.Name], PriorityLevel.AboveNormal,
            new GuardianSettings(GameCpuSets: true, ObsCpuSets: true, PowerPlanDuringGame: true, StandbyPurge: true, Lower: [background.Name]));
        var guardian = new GuardianService(policy, log, echo: false, system);
        var phase = 0;
        var active = new List<bool>();

        guardian.RunWhile(() => phase < 4, gameRunning =>
        {
            active.Add(gameRunning);
            switch (phase++)
            {
                case 0:
                    system.Visible = [game, background, obs, protectedProcess];
                    break;
                case 1:
                    Assert.Equal(ProcessPriorityClass.AboveNormal, game.Priority);
                    Assert.Equal(ProcessPriorityClass.BelowNormal, background.Priority);
                    Assert.Equal(ProcessPriorityClass.AboveNormal, obs.Priority);
                    Assert.Equal(ProcessPriorityClass.Normal, protectedProcess.Priority);
                    Assert.Equal(PowerPlans.Novais, system.Plan);
                    break;
                case 2:
                    system.Visible = [background, obs, protectedProcess];
                    break;
            }
        });

        Assert.Equal([false, true, true, false], active);
        Assert.Equal(ProcessPriorityClass.Normal, background.Priority);
        Assert.Equal(ProcessPriorityClass.Normal, obs.Priority);
        Assert.Equal([(20, true), (20, false)], system.Efficiency);
        Assert.Equal(["20:3,4", "30:3,4", "10:1,2", "20:", "30:", "10:"], system.CpuAssignments);
        Assert.Equal([PowerPlans.Novais, originalPlan], system.PlanChanges);
        Assert.Equal(1, system.Pauses);
        Assert.Equal(2, system.Resumes);
        Assert.Equal(1, system.Purges);
        Assert.Equal(2, system.Notifications.Count);
        Assert.Contains(log.Messages, line => line.Contains(Strings.T("legacy.4e43202a17175887"), StringComparison.Ordinal));
        Assert.Contains(log.Messages, line => line.Contains("Process Guardian", StringComparison.Ordinal));
    }

    [Fact]
    public void GuardianLeavesProtectedGameAndWarnsOnlyOnceWhenMemoryListsAreUnavailable()
    {
        using var log = new MenuFixture();
        var game = new ProcessModel(10, "protected-game");
        var system = new Runtime { Visible = [game], MemoryUnavailable = true, CanUseDesktopPlan = false };
        var policy = new GuardianPolicy(new ProcessCatalog([]), [game.Name], PriorityLevel.High,
            new GuardianSettings(GameCpuSets: true, PowerPlanDuringGame: true, WifiScanOff: false),
            protectedGameExecutables: [game.Name]);
        var guardian = new GuardianService(policy, log, echo: false, system);
        var loops = 0;

        guardian.RunWhile(() => loops < 2, active =>
        {
            Assert.True(active);
            loops++;
        });

        Assert.Equal(ProcessPriorityClass.Normal, game.Priority);
        Assert.Empty(system.CpuAssignments);
        Assert.Empty(system.PlanChanges);
        Assert.Equal(0, system.Pauses);
        LocalizedAssert.Contains("anti-cheat protegido", "anti-cheat protected", string.Join("\n", log.Messages));
        LocalizedAssert.Contains("Tudo restaurado", "All settings restored", Assert.Single(log.Messages,
            line => line.Contains("Process Guardian", StringComparison.Ordinal)));
        Assert.Single(log.Messages, line => line.Contains("fixture memory failure", StringComparison.Ordinal));
    }

    [Fact]
    public void GuardianRestoresPriorityOnCancellationButLeavesAReusedProcessIdUntouched()
    {
        using var log = new MenuFixture();
        var game = new ProcessModel(10, "sample");
        var worker = new ProcessModel(20, "worker");
        var replacement = new ProcessModel(20, "replacement") { Priority = ProcessPriorityClass.High };
        var system = new Runtime { Visible = [game, worker] };
        var policy = new GuardianPolicy(new ProcessCatalog([]), [game.Name], settings: new GuardianSettings(Lower: [worker.Name]));
        var guardian = new GuardianService(policy, log, echo: false, system);
        var run = true;

        guardian.RunWhile(() => run, _ => { system.Visible = [game, replacement]; run = false; });

        Assert.Equal(ProcessPriorityClass.Normal, game.Priority);
        Assert.Equal(ProcessPriorityClass.High, replacement.Priority);
        Assert.Empty(system.PlanChanges);
        Assert.Equal(1, system.Resumes);
    }

    [Fact]
    public void GuardianDoesNotActivateGamePlanWhenPowerSourceIsUnknown()
    {
        using var log = new MenuFixture();
        var game = new ProcessModel(10, "unknown-power-game");
        var system = new Runtime { Visible = [game], Source = PowerSource.Unknown };
        var policy = new GuardianPolicy(new ProcessCatalog([]), [game.Name], PriorityLevel.High,
            new GuardianSettings(PowerPlanDuringGame: true));
        var guardian = new GuardianService(policy, log, echo: false, system);
        var loops = 0;

        guardian.RunWhile(() => loops < 2, _ => loops++);

        Assert.Empty(system.PlanChanges);
        Assert.Contains(log.Messages, line => line.Contains(Strings.T("guardian.powerUnknown"), StringComparison.Ordinal));
    }

    private sealed class ProcessModel(int id, string name) : IGuardianProcess
    {
        public int Id => id;
        public string Name => name;
        public ProcessPriorityClass Priority { get; set; } = ProcessPriorityClass.Normal;
        public TimeSpan CpuTime => TimeSpan.FromSeconds(1);
        public long WorkingSetBytes => 1L << 30;
        public void Dispose() { }
    }

    private sealed class Runtime : IGuardianRuntime
    {
        public ProcessModel[] Visible { get; set; } = [];
        public PowerSource Source { get; set; } = PowerSource.Ac;
        public PowerSource PowerSource => Source;
        public IReadOnlyList<uint> BackgroundSets() => [3, 4];
        public IReadOnlyList<uint> GameSets() => [1, 2];
        public bool DualCcdX3d => false;
        public bool CanUseDesktopPlan { get; init; } = true;
        public bool MemoryUnavailable { get; init; }
        public Guid Plan { get; private set; } = Guid.NewGuid();
        public List<Guid> PlanChanges { get; } = [];
        public List<(int, bool)> Efficiency { get; } = [];
        public List<string> CpuAssignments { get; } = [];
        public List<string> Notifications { get; } = [];
        public int Purges { get; private set; }
        public int Pauses { get; private set; }
        public int Resumes { get; private set; }
        public IEnumerable<IGuardianProcess> Processes() => Visible;
        public IGuardianProcess OpenProcess(int id) => Visible.FirstOrDefault(process => process.Id == id) ?? throw new ArgumentException("gone");
        public bool SetEfficiency(int id, bool enabled) { Efficiency.Add((id, enabled)); return true; }
        public bool SetCpuSets(int id, IReadOnlyList<uint> ids)
        {
            CpuAssignments.Add(FormattableString.Invariant($"{id}:{string.Join(',', ids)}"));
            return true;
        }
        public double? MemoryUsedPercent() => 95;
        public MemoryStats ReadMemoryLists() => MemoryUnavailable ? throw new InvalidOperationException("fixture memory failure") : new(100L << 20, 5L << 30);
        public double? ReadVramPercent() => 97;
        public bool PurgeStandby() { Purges++; return true; }
        public bool HasNovaisPlan() => true;
        public Guid? ActivePlan() => Plan;
        public bool ActivatePlan(Guid id) { PlanChanges.Add(id); Plan = id; return true; }
        public int PauseWifi(IActionLog log) { Pauses++; return 1; }
        public void ResumeWifi(IActionLog log) => Resumes++;
        public void Notify(string message, IActionLog log) => Notifications.Add(message);
    }
}
