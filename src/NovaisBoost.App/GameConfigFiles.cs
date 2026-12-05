using System.Diagnostics;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Game configuration files on disk. The byte-level logic (encoding, exact restore) is in Core.ConfigFiles.</summary>
internal sealed class WindowsConfigFiles : IConfigFiles
{
    public ConfigFileState Read(ConfigFileAction action) =>
        ConfigFiles.Read(action, File.Exists(action.Path) ? File.ReadAllBytes(action.Path) : null);

    public void Write(ConfigFileAction action, ConfigFileState state)
    {
        var info = new FileInfo(action.Path);
        if (!info.Exists)
            throw new FileNotFoundException(global::NovaisBoost.Core.Strings.T("legacy.202560562bc39631", ((object?)(info.Name) ?? string.Empty)), action.Path);
        if (info.IsReadOnly)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.a63cbece48cb16cb", ((object?)(info.Name) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.ec478e1329a2208b"));

        var updated = ConfigFiles.Compute(action, File.ReadAllBytes(action.Path), state);
        // Atomic replace: the game never sees a half-written file.
        var temporary = action.Path + ".novais-" + Guid.NewGuid().ToString("N")[..8];
        try
        {
            File.WriteAllBytes(temporary, updated);
            File.Move(temporary, action.Path, overwrite: true);
        }
        finally
        {
            File.Delete(temporary);
        }
    }

    public bool IsInUse(ConfigFileAction action) => action.LockedBy.Any(name =>
    {
        var processes = Process.GetProcessesByName(name);
        foreach (var process in processes)
            process.Dispose();
        return processes.Length > 0;
    });
}

/// <summary>Finds the files of each game preset on this PC and turns the presets into reviewable tweaks.</summary>
internal static class GamePresetFiles
{
    /// <summary>Presets for the installed games, with their files resolved (one per Steam account for Steam games).</summary>
    public static IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> Find(IReadOnlyList<InstalledGame> installed)
    {
        if (installed.Count == 0)
            return [];
        var tokens = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["%LOCALAPPDATA%"] = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            ["%APPDATA%"] = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            ["%USERPROFILE%"] = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile),
            // Documents can be redirected (OneDrive), so it is not always %USERPROFILE%\Documents.
            ["{documents}"] = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments)
        };
        return Find(installed, DataCatalog.Presets(), tokens, SteamUserdata(), ReadVersion);
    }

    internal static IReadOnlyList<(GamePreset Preset, IReadOnlyList<ResolvedPresetFile> Files)> Find(
        IReadOnlyList<InstalledGame> installed, IEnumerable<GamePreset> presets, IReadOnlyDictionary<string, string> tokens,
        (string Account, string Folder)[] steamAccounts, Func<string, string?> readVersion)
    {
        var versions = installed.ToLookup(game => game.Game.Id, game => readVersion(game.ExecutablePath), StringComparer.Ordinal);
        var result = new List<(GamePreset, IReadOnlyList<ResolvedPresetFile>)>();
        foreach (var preset in presets.Where(preset => versions.Contains(preset.Id) && versions[preset.Id].All(version => GamePresets.MatchesVersion(preset, version))))
        {
            var files = new List<ResolvedPresetFile>();
            foreach (var file in preset.Files)
            {
                if (file.Path.Contains("{steamUserdata}", StringComparison.OrdinalIgnoreCase))
                {
                    // Only accounts that already played the game (the file exists), so other Steam users are not listed.
                    foreach (var (account, folder) in steamAccounts)
                        if (GamePresets.Resolve(file.Path, new Dictionary<string, string>(tokens, StringComparer.OrdinalIgnoreCase) { ["{steamUserdata}"] = folder }) is { } path &&
                            File.Exists(path))
                            files.Add(new ResolvedPresetFile(file, path, account));
                }
                else if (GamePresets.Resolve(file.Path, tokens) is { } path)
                {
                    // A "*" folder means one folder per game account (e.g. Rainbow Six Siege): every one that has the file.
                    if (TrySplitDirectoryWildcard(path, out var parent, out var suffix))
                    {
                        if (Directory.Exists(parent))
                            foreach (var folder in Directory.EnumerateDirectories(parent))
                                if (Path.Combine(folder, suffix) is var candidate && File.Exists(candidate))
                                    files.Add(new ResolvedPresetFile(file, candidate, Path.GetFileName(folder)));
                    }
                    else
                        files.Add(new ResolvedPresetFile(file, path));
                }
            }
            if (files.Count > 0)
                result.Add((preset, files));
        }
        return result;
    }

    private static string? ReadVersion(string file)
    {
        try
        {
            var version = FileVersionInfo.GetVersionInfo(file);
            return new Version(version.FileMajorPart, version.FileMinorPart, version.FileBuildPart, version.FilePrivatePart).ToString();
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            return null;
        }
    }

    /// <summary>Splits a single directory wildcard without assuming the host's path separator.</summary>
    private static bool TrySplitDirectoryWildcard(string path, out string parent, out string suffix)
    {
        parent = string.Empty;
        suffix = string.Empty;
        var normalized = path.Replace('\\', '/');
        var marker = normalized.IndexOf("/*/", StringComparison.Ordinal);
        if (marker <= 0 || normalized.IndexOf('*', marker + 3) >= 0)
            return false;

        parent = normalized[..marker];
        suffix = normalized[(marker + 3)..];
        return suffix.Length > 0 && !suffix.Contains('*');
    }

    private static (string Account, string Folder)[] SteamUserdata()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Software\Valve\Steam");
        if (key?.GetValue("SteamPath") is not string steam)
            return [];
        var userdata = Path.Combine(steam.Replace('/', '\\'), "userdata");
        return Directory.Exists(userdata)
            ? Directory.EnumerateDirectories(userdata).Select(folder => (Path.GetFileName(folder), folder))
                .Where(item => item.Item1.All(char.IsDigit) && item.Item1 != "0").ToArray()
            : [];
    }
}
