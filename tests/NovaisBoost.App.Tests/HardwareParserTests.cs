using NovaisBoost.App;
using NovaisBoost.Core;
using System.Text.Json;

namespace NovaisBoost.App.Tests;

public sealed class HardwareParserTests
{
    [Fact]
    public void SteamLibraryParserNormalizesEveryQuotedPath()
    {
        const string source = """
            "libraryfolders"
            {
                "0" { "path" "C:\\Program Files (x86)\\Steam" }
                "1" { "path" "D:\\Games\\SteamLibrary" }
            }
            """;

        Assert.Equal([@"C:\Program Files (x86)\Steam", @"D:\Games\SteamLibrary"],
            GameLibrary.ParseSteamLibraryPaths(source));
        Assert.Empty(GameLibrary.ParseSteamLibraryPaths("no libraries"));
    }

    [Fact]
    public void NvidiaBarParserAcceptsTheReportedTotalAndRejectsMissingData()
    {
        Assert.True(WindowsHardwareProbe.ParseNvidiaBar1("BAR1 Memory Usage\n Total : 512 MiB"));
        Assert.False(WindowsHardwareProbe.ParseNvidiaBar1("BAR1 Memory Usage\r\n Total : 256 MiB"));
        Assert.Null(WindowsHardwareProbe.ParseNvidiaBar1("No BAR1 data"));
        Assert.Null(WindowsHardwareProbe.ParseNvidiaBar1("BAR1 Memory Usage\n Total : 999999999999999999999 MiB"));
    }

    [Fact]
    public void LauncherLocationsAcceptValidMetadataAndKeepScanningAfterMalformedFiles()
    {
        using var fixture = new MenuFixture();
        var steam = Path.Combine(fixture.Directory, "steam");
        var extra = Path.Combine(fixture.Directory, "extra");
        var steamApps = Directory.CreateDirectory(Path.Combine(steam, "steamapps"));
        var manifest = Directory.CreateDirectory(Path.Combine(fixture.Directory, "manifests"));
        var epic = Path.Combine(fixture.Directory, "epic");
        File.WriteAllText(Path.Combine(steamApps.FullName, "libraryfolders.vdf"), $"\"path\" \"{extra.Replace("\\", "\\\\", StringComparison.Ordinal)}\"");
        File.WriteAllText(Path.Combine(manifest.FullName, "valid.item"), JsonSerializer.Serialize(new { InstallLocation = Path.Combine(epic, "game") }));
        File.WriteAllText(Path.Combine(manifest.FullName, "wrong-type.item"), "{\"InstallLocation\":99}");
        File.WriteAllText(Path.Combine(manifest.FullName, "corrupt.item"), "{");

        var roots = GameLibrary.LauncherRoots([fixture.Directory], steam, manifest.FullName, fixture).ToArray();
        Assert.Equal(7, roots.Length);
        Assert.Contains(Path.Combine(fixture.Directory, "Riot Games"), roots);
        Assert.Contains(Path.Combine(extra, "steamapps", "common"), roots);
        Assert.Contains(epic, roots);
        Assert.Contains(fixture.Messages, message => message.Contains("corrupt.item", StringComparison.Ordinal));
        Assert.Empty(GameLibrary.LauncherRoots([], null, Path.Combine(fixture.Directory, "missing"), fixture));
    }

    [Fact]
    public void InstalledGamesUseKnownFolderAndExecutableNamesAndMergeRunningEntries()
    {
        using var fixture = new MenuFixture();
        var games = DataCatalog.Games();
        var game = games.Single(item => item.Id == "cs2");
        var obs = games.Single(item => item.Id == "obs");
        var expected = Path.Combine(fixture.Directory, game.Folders[0], "game", "bin", "cs2.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(expected)!);
        File.WriteAllText(expected, "fixture");
        File.WriteAllText(Path.Combine(Path.GetDirectoryName(expected)!, "unknown.exe"), "fixture");
        var extra = Path.Combine(fixture.Directory, "obs64.exe");

        var result = GameLibrary.Detect([game, obs], fixture, [fixture.Directory, fixture.Directory, Path.Combine(fixture.Directory, "missing")],
            () => [new InstalledGame(game, expected), new InstalledGame(obs, extra)]);

        Assert.Equal([expected, extra], result.Select(item => item.ExecutablePath));
        Assert.Contains("Jogos detectados: 2.", fixture.Messages);
    }
}
