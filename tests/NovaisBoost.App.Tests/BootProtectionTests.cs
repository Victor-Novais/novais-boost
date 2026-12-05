using System.ComponentModel;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class BootProtectionTests
{
    [Fact]
    public void ApprovedRebootTweakArmsBothTasksAndHealthyLogonDisarmsWithoutReverting()
    {
        using var fixture = new MenuFixture();
        var system = new BootSystem();
        var action = MenuFixture.Tweak("boot-test", "Ajuste de reinício") with { RequiresReboot = true };
        var app = fixture.Create([action], bootSystem: system);

        var output = ConsoleReviewTests.Draw(ui => ui.Run(ConsoleUi.ReadChoice), app, "2\n1\nA\nS\n0\n");
        LocalizedAssert.Contains("Proteção ligada", "Protection is on", output);
        Assert.Equal([Schedules.BootGuard.Id, Schedules.BootConfirm.Id], system.Registered);
        Assert.Equal(app.Owner, BootGuard.Load(fixture.Directory)?.Owner);
        Assert.Equal(1, fixture.Values[action.Id].Value.GetInt32());
        system.ThrowWhenRemoving = true;
        Assert.Equal(0, BootProtection.OnLogon(app));
        Assert.Equal(system.Registered, system.Removed);
        Assert.Empty(system.Notifications);
        Assert.NotNull(app.Snapshots.GetActive());
        Assert.Null(BootGuard.Load(fixture.Directory));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BootRecoversAfterAllowedAttemptsOrDefersToLogonIfTheHiveCannotBeMounted(bool cannotMount)
    {
        using var fixture = new MenuFixture();
        var system = new BootSystem { CannotMount = cannotMount };
        var action = MenuFixture.Tweak("boot-test", "Ajuste de reinício");
        var app = fixture.Create([action], bootSystem: system);
        system.App = app;
        app.Engine.Apply(action, dryRun: false);
        BootProtection.Arm(app, app.Owner);

        for (var attempt = 0; attempt < BootGuard.MaxFailedBoots; attempt++)
        {
            Assert.Equal(0, BootProtection.OnBoot(fixture.Directory, fixture, system));
            Assert.True(fixture.Values.ContainsKey(action.Id));
        }
        Assert.Equal(0, BootProtection.OnBoot(fixture.Directory, fixture, system));
        Assert.Equal([app.Owner], system.Mounted);
        Assert.Equal(cannotMount, fixture.Values.ContainsKey(action.Id));
        Assert.True(Assert.IsType<BootGuardState>(BootGuard.Load(fixture.Directory)).Triggered);
        Assert.Equal(!cannotMount, system.HiveDisposed);
        Assert.Equal(0, BootProtection.OnLogon(app));
        Assert.Empty(fixture.Values);
        Assert.Null(app.Snapshots.GetActive());
        Assert.Null(BootGuard.Load(fixture.Directory));
        Assert.Contains(Strings.T("legacy.8d2f26841f972881"), Assert.Single(system.Notifications));
    }

    [Fact]
    public void FailedLogonKeepsThePendingBackupAndReportsFailure()
    {
        using var fixture = new MenuFixture();
        var system = new BootSystem();
        var action = MenuFixture.Tweak("boot-test", "Ajuste de reinício");
        var app = fixture.Create([action], bootSystem: system);
        app.Engine.Apply(action, dryRun: false);
        BootGuard.Save(fixture.Directory, new BootGuardState(app.Owner, DateTimeOffset.UnixEpoch, Triggered: true));
        fixture.BeforeWrite = _ => throw new IOException("reversão falhou");

        Assert.Equal(1, BootProtection.OnLogon(app));
        Assert.True(Assert.IsType<SnapshotInfo>(app.Snapshots.GetActive()).Pending);
        Assert.True(Assert.IsType<BootGuardState>(BootGuard.Load(fixture.Directory)).Triggered);
        Assert.Contains(Strings.T("legacy.7867727a032fd96e"), Assert.Single(system.Notifications));
        Assert.Empty(system.Removed);
    }

    private sealed class BootSystem : IBootProtectionSystem, IDisposable
    {
        public AppServices? App { get; set; }
        public bool CannotMount { get; init; }
        public bool ThrowWhenRemoving { get; set; }
        public bool HiveDisposed { get; private set; }
        public List<string> Registered { get; } = [];
        public List<string> Removed { get; } = [];
        public List<string> Mounted { get; } = [];
        public List<string> Notifications { get; } = [];
        public bool IsRegistered(ScheduleDefinition schedule) => Registered.Contains(schedule.Id) && !Removed.Contains(schedule.Id);
        public void Register(ScheduleDefinition schedule) => Registered.Add(schedule.Id);
        public void Remove(ScheduleDefinition schedule)
        {
            Removed.Add(schedule.Id);
            if (ThrowWhenRemoving)
                throw new Win32Exception(2);
        }
        public IDisposable MountUser(string owner, IActionLog log)
        {
            Mounted.Add(owner);
            if (CannotMount)
                throw new UnauthorizedAccessException();
            return this;
        }
        public AppServices ForUser(string directory, string owner, IActionLog log) => Assert.IsType<AppServices>(App);
        public void Notify(string title, string message, IActionLog log) => Notifications.Add(message);
        public void Dispose() => HiveDisposed = true;
    }
}
