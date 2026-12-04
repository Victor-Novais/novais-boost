using NovaisBoost.Core;

namespace NovaisBoost.Tests;

/// <summary>F30.16: the eight repairs added to reach 15, each on fakes (nothing touches the real system).</summary>
public sealed partial class TweakEngineTests
{
    private const string DefenderTasks = @"\Microsoft\Windows\Windows Defender\";

    private static RegistryAction RegistryOf(string repairId, string valueName) =>
        Repair(repairId).Actions.OfType<RegistryAction>().Single(action => action.ValueName == valueName);

    private void SeedDword(string repairId, string valueName, int value) =>
        _windows.Seed(RegistryOf(repairId, valueName), RegistryValue.From(RegistryValueType.Dword, value));

    [Fact]
    public void RepairCatalogHasFifteenDocumentedRepairsWithSourceAndBothLanguages()
    {
        var repairs = TweakCatalog.LoadRepairs();
        Assert.True(repairs.Count >= 15, $"{repairs.Count} reparos");
        foreach (var repair in repairs.Where(repair => repair.Name.StartsWith("repair.", StringComparison.Ordinal)))
        {
            Assert.Equal(TweakEvidence.Documented, repair.Evidence);
            Assert.StartsWith("https://learn.microsoft.com/", repair.Source?.AbsoluteUri, StringComparison.Ordinal);
            Assert.NotNull(repair.Compat.Os);
            foreach (var key in new[] { repair.Name, repair.Description, repair.Risk })
                foreach (var language in Strings.Languages)
                    Assert.NotEqual(key, Strings.In(language, key));
        }
        Assert.Equal(repairs.Count, repairs.Select(repair => repair.Id).Distinct().Count());
    }

    [Fact]
    public void BootSecurityChecksAreRemovedAndExplicitNoIsLeftAlone()
    {
        _windows.Bcd["testsigning"] = "yes";
        _windows.Bcd["nointegritychecks"] = "no";
        _windows.Bcd["disableelamdrivers"] = "yes";
        var repair = Repair("repair-boot-integrity");
        Assert.Equal(2, Engine.Detect(repair).Count);

        Engine.Apply(repair, dryRun: false);
        Assert.Equal(["nointegritychecks"], _windows.Bcd.Keys);
        Assert.Empty(Engine.Detect(repair));
        Engine.RevertAll(dryRun: false);
        Assert.Equal("yes", _windows.Bcd["testsigning"]);
        Assert.Equal("yes", _windows.Bcd["disableelamdrivers"]);
    }

    [Fact]
    public void BootLimitsAreRemovedButABooleanNoIsKept()
    {
        _windows.Bcd["numproc"] = "4";
        _windows.Bcd["truncatememory"] = "0x100000000";
        _windows.Bcd["onecpu"] = "no";
        var repair = Repair("repair-boot-limits");
        Assert.Equal(2, Engine.Detect(repair).Count);
        Engine.Apply(repair, dryRun: false);
        Assert.Equal(["onecpu"], _windows.Bcd.Keys);
        Engine.RevertAll(dryRun: false);
        Assert.Equal("4", _windows.Bcd["numproc"]);
    }

    [Theory]
    [InlineData("AlwaysOff", 1)]
    [InlineData("OptIn", 0)]
    [InlineData("OptOut", 0)]
    [InlineData("AlwaysOn", 0)]
    [InlineData(null, 0)]
    public void DepIsRepairedOnlyWhenItIsAlwaysOff(string? value, int changes)
    {
        if (value is not null)
            _windows.Bcd["nx"] = value;
        var repair = Repair("repair-dep");
        Assert.Equal(changes, Engine.Detect(repair).Count);
        if (changes == 0)
            return;
        Engine.Apply(repair, dryRun: false);
        Assert.Empty(_windows.Bcd);
        Engine.RevertAll(dryRun: false);
        Assert.Equal("AlwaysOff", _windows.Bcd["nx"], ignoreCase: true);
    }

    [Theory]
    [InlineData("repair-smartscreen-policy", "EnableSmartScreen", 0, true)]
    [InlineData("repair-smartscreen-policy", "EnableSmartScreen", 1, false)]
    [InlineData("repair-security-center-hidden", "HideSystray", 1, true)]
    [InlineData("repair-security-center-hidden", "DisableNotifications", 0, false)]
    public void PolicyRepairsRemoveOnlyTheValueThatDisablesProtection(string id, string name, int seeded, bool repaired)
    {
        SeedDword(id, name, seeded);
        var repair = Repair(id);
        Assert.Equal(repaired, Engine.Detect(repair).Count == 1);
        if (!repaired)
            return;
        Engine.Apply(repair, dryRun: false);
        Assert.Null(_windows.Read(RegistryOf(id, name)).Value);
        Assert.Empty(Engine.Detect(repair));
        Engine.RevertAll(dryRun: false);
        Assert.Equal(seeded, _windows.Read(RegistryOf(id, name)).Value!.Value.GetInt32());
    }

    [Fact]
    public void FirewallPolicyIsFixedPerProfile()
    {
        var repair = Repair("repair-firewall-policies");
        var domain = repair.Actions.OfType<RegistryAction>().Single(action => action.Path.EndsWith("DomainProfile", StringComparison.Ordinal));
        var standard = repair.Actions.OfType<RegistryAction>().Single(action => action.Path.EndsWith("StandardProfile", StringComparison.Ordinal));
        _windows.Seed(domain, RegistryValue.From(RegistryValueType.Dword, 0));
        _windows.Seed(standard, RegistryValue.From(RegistryValueType.Dword, 1));
        Assert.Contains("DomainProfile", Assert.Single(Engine.Detect(repair)).Target);
        Engine.Apply(repair, dryRun: false);
        Assert.Null(_windows.Read(domain).Value);
        Assert.Equal(1, _windows.Read(standard).Value!.Value.GetInt32());
    }

    [Fact]
    public void UacIsTurnedBackOnAndRevertedToOff()
    {
        SeedDword("repair-uac", "EnableLUA", 0);
        var repair = Repair("repair-uac");
        Assert.True(repair.RequiresReboot);
        Engine.Apply(repair, dryRun: false);
        Assert.Equal(1, _windows.Read(RegistryOf("repair-uac", "EnableLUA")).Value!.Value.GetInt32());
        Engine.RevertAll(dryRun: false);
        Assert.Equal(0, _windows.Read(RegistryOf("repair-uac", "EnableLUA")).Value!.Value.GetInt32());
    }

    [Fact]
    public void DisabledMaintenanceTasksAreEnabledAndMissingOnesAreSkipped()
    {
        _windows.Tasks[@"\Microsoft\Windows\Defrag\ScheduledDefrag"] = false;
        _windows.Tasks[DefenderTasks + "Windows Defender Cleanup"] = false;
        _windows.Tasks[DefenderTasks + "Windows Defender Verification"] = true;
        var repair = Repair("repair-scheduled-maintenance");
        Assert.Equal(2, Engine.Detect(repair).Count);

        Engine.Apply(repair, dryRun: false);
        Assert.True(_windows.Tasks[@"\Microsoft\Windows\Defrag\ScheduledDefrag"]);
        Assert.True(_windows.Tasks[DefenderTasks + "Windows Defender Cleanup"]);
        Assert.Equal(3, _windows.Tasks.Count);
        Engine.RevertAll(dryRun: false);
        Assert.False(_windows.Tasks[@"\Microsoft\Windows\Defrag\ScheduledDefrag"]);
        Assert.True(_windows.Tasks[DefenderTasks + "Windows Defender Verification"]);
    }
}
