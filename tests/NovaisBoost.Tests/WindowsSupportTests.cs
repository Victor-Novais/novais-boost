using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class WindowsSupportTests
{
    [Theory]
    [InlineData(26200, WindowsSupportLevel.Full, "win11")]
    [InlineData(22000, WindowsSupportLevel.Full, "win11")]
    [InlineData(19045, WindowsSupportLevel.ReadOnly, "win10")]
    [InlineData(19044, WindowsSupportLevel.ReadOnly, "win10")]
    [InlineData(19043, WindowsSupportLevel.Unsupported, "win10")]
    [InlineData(0, WindowsSupportLevel.Unsupported, "win10")]
    public void BuildsMapToFamilyAndSupportLevel(int build, WindowsSupportLevel level, string family)
    {
        Assert.Equal(level, WindowsSupport.Level(build));
        Assert.Equal(family, WindowsSupport.Family(build));
    }

    [Fact]
    public void OnlyWindows10AndOlderBuildsGetANotice()
    {
        Assert.Null(WindowsSupport.Notice(26100));
        Assert.Contains("Windows 11", WindowsSupport.Notice(19045), StringComparison.Ordinal);
        Assert.Contains("18363", WindowsSupport.Notice(18363), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("26100", null)]
    [InlineData("22631", "compatibility.osMinBuild")]
    [InlineData("19045", "compatibility.osWindows11Only")]
    [InlineData("", "compatibility.osUnknown")]
    [InlineData("abc", "compatibility.osUnknown")]
    public void Windows11OnlyTweakWithMinimumBuildChecksTheRunningBuild(string build, string? reasonKey)
    {
        var reason = Compatibility.CheckOs(new OsCompatibility(["win11"], 26100), build);
        if (reasonKey is null)
            Assert.Null(reason);
        else
            Assert.Equal(Strings.T(reasonKey, 26100, build).Split('{')[0], reason!.Split('{')[0]);
    }

    [Fact]
    public void Windows10OnlyTweakIsBlockedOnWindows11()
    {
        Assert.Equal(Strings.T("compatibility.osWindows10Only"), Compatibility.CheckOs(new OsCompatibility(["win10"]), "22631"));
        Assert.Null(Compatibility.CheckOs(new OsCompatibility(["win10"]), "19045"));
    }

    [Fact]
    public void EveryCatalogEntryDeclaresTheWindowsFamilies()
    {
        var all = TweakCatalog.LoadEmbedded().Concat(TweakCatalog.LoadRepairs()).Concat(TweakCatalog.LoadDynamicTemplates()).ToArray();
        Assert.NotEmpty(all);
        Assert.All(all, tweak =>
        {
            Assert.NotNull(tweak.Compat.Os);
            Assert.NotEmpty(tweak.Compat.Os!.Windows);
            Assert.All(tweak.Compat.Os.Windows, family => Assert.Contains(family, new[] { "win10", "win11" }));
        });
        Assert.Contains("win11", Assert.Single(all, tweak => tweak.Id == "recall-off").Compat.Os!.Windows);
        Assert.Equal(26100, all.Single(tweak => tweak.Id == "recall-off").Compat.Os!.MinBuild);
    }

    [Fact]
    public void SchemaRejectsAnEntryWithoutTheOsField()
    {
        const string json = """
            {
              "id": "no-os", "name": "Ajuste", "description": "Descrição", "category": "Sistema", "level": "safe",
              "evidence": "documented", "risk": "Baixo", "requiresReboot": false, "compat": { "hardware": [], "antiCheat": [] },
              "actions": [ { "type": "registry", "hive": "currentUser", "path": "Software\\Example", "valueName": "X",
                "operation": "delete", "expected": null } ]
            }
            """;
        Assert.Throws<InvalidDataException>(() => TweakCatalog.Parse(json, "no-os.json"));
    }
}
