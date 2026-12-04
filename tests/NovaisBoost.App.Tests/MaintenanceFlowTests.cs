using System.ComponentModel;
using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class MaintenanceFlowTests
{
    [Fact]
    public void HealthTaskStoresItsReportAndContinuesAfterARecoverableIntegrityWarning()
    {
        using var fixture = new MenuFixture();
        var system = new MaintenanceDouble { WarnOnIntegrity = true };
        var app = fixture.Create([], maintenance: system);

        Assert.Equal(0, MaintenanceTasks.Run("saude", app));

        Assert.Equal([
            "Dism.exe /Online /Cleanup-Image /RestoreHealth",
            "sfc.exe /scannow",
            "Dism.exe /Online /Cleanup-Image /StartComponentCleanup",
            "restore-point"
        ], system.Calls);
        Assert.Contains(fixture.Messages, item => item.Contains("CBS.log", StringComparison.Ordinal));
        var folder = Path.Combine(fixture.Directory, "reports");
        Assert.Single(Directory.GetFiles(folder, "diagnostico-*.json"));
        Assert.Single(File.ReadAllLines(Path.Combine(folder, "history.jsonl")));
        Assert.Null(app.Snapshots.GetActive());
    }

    [Fact]
    public void CleanupSsdAndDriverTasksCallOnlyTheirSelectedOperations()
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Disks = [new("Drive [teste]", DiskMedia.Ssd, "NVMe", DiskHealth.Warning, 1L << 40, true)],
            Gpus = [new("NVIDIA GeForce RTX 4070", "1.2", new DateOnly(2020, 1, 1), null, null)]
        };
        var system = new MaintenanceDouble();
        var app = fixture.Create([], maintenance: system);

        Assert.Equal(0, MaintenanceTasks.Run("limpeza", app));
        Assert.Contains(system.Targets, target => target.Kind == CleanupKind.Regular);
        Assert.DoesNotContain(system.Targets, target => target.Kind == CleanupKind.ShaderCache);
        Assert.DoesNotContain(system.Targets, target => target.Kind == CleanupKind.Browser);
        Assert.Equal(0, MaintenanceTasks.Run("ssd", app));
        Assert.Equal(0, MaintenanceTasks.Run("drivers", app));
        Assert.Equal(["clean", "recycle-bin", "delivery", "defrag.exe /C /O /H"], system.Calls);
        Assert.Contains("RTX 4070", Assert.Single(system.Notifications));
        Assert.Contains(fixture.Messages, item => item.Contains("Drive [teste]", StringComparison.Ordinal));
        Assert.Empty(fixture.Events);
    }

    [Fact]
    public void ReapplyTouchesOnlyStillApplicableDriftedTweaksAndOnlyCleansShaderCacheAfterDriverChange()
    {
        using var fixture = new MenuFixture();
        var active = MenuFixture.Tweak("manual", "Ajuste");
        var removed = MenuFixture.Tweak("retired", "Removido");
        var catalog = new List<TweakDefinition> { active, removed };
        var system = new MaintenanceDouble();
        var app = fixture.Create(catalog, maintenance: system);
        Assert.Equal(0, MaintenanceTasks.Reapply(app));
        app.Engine.Apply(active, dryRun: false);
        app.Engine.Apply(removed, dryRun: false);
        catalog.Remove(removed);

        Assert.Equal(0, MaintenanceTasks.Run("reaplicar", app));
        Assert.Empty(system.Calls);
        fixture.Values.Remove(active.Id);
        fixture.Hardware = fixture.Hardware with { Gpus = [new("GPU de teste", "2", null, null, null)] };
        app.Refresh();
        Assert.Equal(0, MaintenanceTasks.Run("reaplicar", app));
        Assert.Equal(1, fixture.Values[active.Id].Value.GetInt32());
        Assert.Contains(fixture.Messages, item => item.Contains("retired não existe mais", StringComparison.Ordinal));
        Assert.Contains(fixture.Messages, item => item.Contains("manual tinha sido desfeito", StringComparison.Ordinal));
        Assert.Equal("GPU de teste=2", File.ReadAllText(Path.Combine(fixture.Directory, "gpu-driver.txt")));
        Assert.Equal("clean", Assert.Single(system.Calls));
        Assert.NotEmpty(system.Targets);
        Assert.All(system.Targets, target => Assert.Equal(CleanupKind.ShaderCache, target.Kind));
    }

    [Fact]
    public void ShaderCacheWaitsForTheGameToCloseAndIsCleanedOnlyOnce()
    {
        using var fixture = new MenuFixture();
        var system = new MaintenanceDouble();
        var app = fixture.Create([], maintenance: system);
        var marker = Path.Combine(fixture.Directory, "gpu-driver.txt");
        File.WriteAllText(marker, "GPU de teste=1");
        fixture.Hardware = fixture.Hardware with { Gpus = [new("GPU de teste", "2", null, null, null)] };
        app.Refresh();

        system.Running.AddRange(["explorer", "CS2", "cs2"]);
        Assert.Equal(0, MaintenanceTasks.Run("reaplicar", app));
        Assert.DoesNotContain("clean", system.Calls);
        Assert.Equal("GPU de teste=1", File.ReadAllText(marker));
        Assert.Contains(fixture.Messages, item => item.Contains("CS2", StringComparison.Ordinal) && !item.Contains("explorer", StringComparison.Ordinal));

        system.Running.Clear();
        system.Running.Add("explorer");
        Assert.Equal(0, MaintenanceTasks.Run("reaplicar", app));
        Assert.Equal(1, system.Calls.Count(call => call == "clean"));
        Assert.All(system.Targets, target => Assert.Equal(CleanupKind.ShaderCache, target.Kind));
        Assert.Equal("GPU de teste=2", File.ReadAllText(marker));

        Assert.Equal(0, MaintenanceTasks.Run("reaplicar", app));
        Assert.Equal(1, system.Calls.Count(call => call == "clean"));
    }

    [Fact]
    public void AFailureOutsideIntegrityStopsTheTaskAndReturnsAnError()
    {
        using var fixture = new MenuFixture();
        var system = new MaintenanceDouble { FailCommand = "defrag.exe" };
        var app = fixture.Create([], maintenance: system);
        Assert.Equal(1, MaintenanceTasks.Run("ssd", app));
        Assert.Contains(fixture.Messages, item => item.Contains("ssd falhou", StringComparison.Ordinal));
        Assert.Equal("defrag.exe /C /O /H", Assert.Single(system.Calls));
    }
}

internal sealed class MaintenanceDouble : IMaintenanceSystem
{
    public List<string> Calls { get; } = [];
    public List<string> Notifications { get; } = [];
    public List<CleanupTarget> Targets { get; } = [];
    public bool WarnOnIntegrity { get; init; }
    public string? FailCommand { get; init; }

    public void Run(TimeSpan timeout, string program, params string[] arguments)
    {
        Calls.Add(program + " " + string.Join(' ', arguments));
        if (program == FailCommand || WarnOnIntegrity && arguments.Contains("/RestoreHealth"))
            throw new Win32Exception(5, "fixture command failure");
    }
    public void Clean(IEnumerable<CleanupTarget> targets, IActionLog log) { Calls.Add("clean"); Targets.AddRange(targets); }
    public void CleanRecycleBin(IActionLog log) => Calls.Add("recycle-bin");
    public void CleanDeliveryOptimization(IActionLog log) => Calls.Add("delivery");
    public void CreateRestorePoint() => Calls.Add("restore-point");
    public void Notify(string title, string message, IActionLog log) => Notifications.Add(message);
    public List<string> Running { get; } = [];
    public IReadOnlyList<string> RunningProcessNames() => Running;
}
