using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Finds installed games in Steam, Epic, Riot, Battle.net, Xbox and Program Files folders, plus running processes.</summary>
internal static partial class GameLibrary
{
    private static readonly EnumerationOptions Search = new()
    {
        RecurseSubdirectories = true, MaxRecursionDepth = 7, IgnoreInaccessible = true, AttributesToSkip = FileAttributes.ReparsePoint
    };

    public static IReadOnlyList<InstalledGame> Detect(IReadOnlyList<GameDefinition> games, IActionLog log) =>
        Detect(games, log, WindowsRoots(log), () => RunningGames(games));

    internal static IReadOnlyList<InstalledGame> Detect(IReadOnlyList<GameDefinition> games, IActionLog log,
        IEnumerable<string> roots, Func<IEnumerable<InstalledGame>> running)
    {
        var directories = roots.Where(Directory.Exists).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
        var found = new Dictionary<string, InstalledGame>(StringComparer.OrdinalIgnoreCase);

        foreach (var game in games)
        {
            var names = game.Executables.ToHashSet(StringComparer.OrdinalIgnoreCase);
            foreach (var root in directories)
            {
                IEnumerable<string> folders;
                try
                {
                    folders = Directory.EnumerateDirectories(root)
                        .Where(folder => game.Folders.Any(name => string.Equals(Path.GetFileName(folder), name, StringComparison.OrdinalIgnoreCase)))
                        .ToArray();
                }
                catch (Exception error) when (error is IOException or UnauthorizedAccessException)
                {
                    continue;
                }
                foreach (var folder in folders)
                foreach (var exe in Directory.EnumerateFiles(folder, "*.exe", Search).Where(path => names.Contains(Path.GetFileName(path))))
                    found.TryAdd(exe, new InstalledGame(game, exe));
            }
        }

        foreach (var game in running())
            found.TryAdd(game.ExecutablePath, game);

        log.Info($"Jogos detectados: {found.Count}.");
        return found.Values.OrderBy(item => item.Game.Name, StringComparer.CurrentCulture).ToArray();
    }

    private static IEnumerable<InstalledGame> RunningGames(IReadOnlyList<GameDefinition> games)
    {
        foreach (var process in Process.GetProcesses())
        {
            using (process)
            {
                var game = games.FirstOrDefault(game => game.Executables.Any(exe =>
                    string.Equals(Path.GetFileNameWithoutExtension(exe), process.ProcessName, StringComparison.OrdinalIgnoreCase)));
                if (game is null)
                    continue;
                string? path = null;
                try
                {
                    path = process.MainModule?.FileName;
                }
                catch (Exception error) when (error is System.ComponentModel.Win32Exception or InvalidOperationException)
                {
                    // Protected (anti-cheat) processes do not expose their path.
                }
                if (path is not null)
                    yield return new InstalledGame(game, path);
            }
        }

    }

    private static IEnumerable<string> WindowsRoots(IActionLog log)
    {
        foreach (var variable in new[] { "ProgramFiles", "ProgramFiles(x86)" })
            if (Environment.GetEnvironmentVariable(variable) is { Length: > 0 } programFiles)
                yield return programFiles;
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        var steam = (key?.GetValue("SteamPath") as string)?.Replace('/', '\\');
        var manifests = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), @"Epic\EpicGamesLauncher\Data\Manifests");
        foreach (var root in LauncherRoots(DriveInfo.GetDrives().Where(drive => drive.DriveType == DriveType.Fixed && drive.IsReady)
                     .Select(drive => drive.Name), steam, manifests, log))
            yield return root;
    }

    internal static IEnumerable<string> LauncherRoots(IEnumerable<string> drives, string? steam, string manifests, IActionLog log)
    {
        foreach (var drive in drives)
        {
            yield return Path.Combine(drive, "Riot Games");
            yield return Path.Combine(drive, "XboxGames");
            yield return Path.Combine(drive, "Games");
            yield return Path.Combine(drive, "Epic Games");
        }

        foreach (var library in SteamLibraries(steam, log))
            yield return Path.Combine(library, "steamapps", "common");

        if (Directory.Exists(manifests))
        {
            foreach (var manifest in Directory.EnumerateFiles(manifests, "*.item"))
            {
                string? location = null;
                try
                {
                    using var document = JsonDocument.Parse(File.ReadAllText(manifest));
                    if (document.RootElement.ValueKind == JsonValueKind.Object &&
                        document.RootElement.TryGetProperty("InstallLocation", out var value) && value.ValueKind == JsonValueKind.String)
                        location = value.GetString();
                }
                catch (Exception error) when (error is JsonException or IOException or UnauthorizedAccessException)
                {
                    log.Warning($"Manifesto da Epic ilegível: {manifest}.");
                }
                if (location is not null && Path.GetDirectoryName(location) is { } parent)
                    yield return parent;
            }
        }
    }

    private static IEnumerable<string> SteamLibraries(string? steam, IActionLog log)
    {
        if (string.IsNullOrWhiteSpace(steam))
            yield break;
        yield return steam;

        var file = Path.Combine(steam, "steamapps", "libraryfolders.vdf");
        string text;
        try
        {
            text = File.Exists(file) ? File.ReadAllText(file) : "";
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            log.Warning($"Biblioteca da Steam ilegível: {error.Message}");
            yield break;
        }
        foreach (var library in ParseSteamLibraryPaths(text))
            yield return library;
    }

    internal static IReadOnlyList<string> ParseSteamLibraryPaths(string text) =>
        [.. SteamPath().Matches(text).Select(match => match.Groups[1].Value.Replace(@"\\", @"\"))];

    [GeneratedRegex("\"path\"\\s+\"([^\"]+)\"")]
    private static partial Regex SteamPath();
}
