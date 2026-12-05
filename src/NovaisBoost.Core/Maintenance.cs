namespace NovaisBoost.Core;

// ---------------------------------------------------------------- Schedules (F6)

public enum ScheduleTrigger { Logon, Daily, Weekly, Monthly, Boot }

/// <param name="Argument">Command line argument passed to NovaisBoost.App.exe.</param>
/// <param name="RunAsSystem">Runs as SYSTEM (boot protection, before anyone logs on).</param>
public sealed record ScheduleDefinition(
    string Id, string Name, string Description, ScheduleTrigger Trigger, DayOfWeek? Day, int? DayOfMonth, TimeOnly? Time, string Argument,
    bool RunAsSystem = false);

public static class Schedules
{
    public const string Folder = @"\NOVAIS boost\";

    public static readonly IReadOnlyList<ScheduleDefinition> All =
    [
        new("guardian", "Process Guardian", global::NovaisBoost.Core.Strings.T("legacy.050ef5f75c481a5e"),
            ScheduleTrigger.Logon, null, null, null, "--guardian"),
        new("reaplicar", global::NovaisBoost.Core.Strings.T("legacy.05e4b91d48c03294"), global::NovaisBoost.Core.Strings.T("legacy.879ab777a8403137"),
            ScheduleTrigger.Daily, null, null, new TimeOnly(12, 0), "--tarefa reaplicar"),
        new("limpeza", "Limpeza semanal", global::NovaisBoost.Core.Strings.T("legacy.c1640061feb1c317"),
            ScheduleTrigger.Weekly, DayOfWeek.Friday, null, new TimeOnly(20, 0), "--tarefa limpeza"),
        new("ssd", global::NovaisBoost.Core.Strings.T("legacy.b89960b06f3659c6"), global::NovaisBoost.Core.Strings.T("legacy.6a1abe6d8c393004"),
            ScheduleTrigger.Weekly, DayOfWeek.Sunday, null, new TimeOnly(15, 0), "--tarefa ssd"),
        new("saude", global::NovaisBoost.Core.Strings.T("legacy.93f9789453ecc434"), global::NovaisBoost.Core.Strings.T("legacy.03801ac4af4721a8"),
            ScheduleTrigger.Monthly, null, 1, new TimeOnly(19, 0), "--tarefa saude"),
        new("drivers", global::NovaisBoost.Core.Strings.T("legacy.c2f2fed3baddf659"), global::NovaisBoost.Core.Strings.T("legacy.d99b9d30bd75cf9a"),
            ScheduleTrigger.Weekly, DayOfWeek.Wednesday, null, new TimeOnly(19, 0), "--tarefa drivers"),
        new("rede", global::NovaisBoost.Core.Strings.T("legacy.38e69e7cb64b3a81"), global::NovaisBoost.Core.Strings.T("legacy.e52b4fc8135764ff"),
            ScheduleTrigger.Weekly, DayOfWeek.Thursday, null, new TimeOnly(21, 0), "--tarefa rede")
    ];

    /// <summary>20.4: armed only after changes that need a restart; not in the user's list of schedules.</summary>
    public static readonly ScheduleDefinition BootGuard = new("protecao-boot", global::NovaisBoost.Core.Strings.T("legacy.6c72a8658158a070"),
        global::NovaisBoost.Core.Strings.T("legacy.931cfb5c4b1d8c40"),
        ScheduleTrigger.Boot, null, null, null, "--tarefa protecao-boot", RunAsSystem: true);

    public static readonly ScheduleDefinition BootConfirm = new("protecao-logon", global::NovaisBoost.Core.Strings.T("legacy.1c4dbd4e1f8a225f"),
        global::NovaisBoost.Core.Strings.T("legacy.c47f1d9640858e6f"),
        ScheduleTrigger.Logon, null, null, null, "--tarefa protecao-logon");

    public static ScheduleDefinition Find(string id) =>
        All.FirstOrDefault(schedule => schedule.Id == id) ?? throw new ArgumentException($"Tarefa desconhecida: {id}.", nameof(id));
}

// ---------------------------------------------------------------- Cleanup (F6)

/// <summary>Regular runs every week; ShaderCache after a driver change; Browser and Launcher only with opt-in in settings.json.</summary>
public enum CleanupKind { Regular, ShaderCache, Browser, Launcher }

/// <param name="Path">May contain environment variables such as %TEMP%.</param>
/// <param name="MinAgeDays">Only files older than this are deleted (files in use are always skipped).</param>
/// <param name="Pattern">File name pattern inside <paramref name="Path"/>.</param>
/// <param name="Recursive">Also walk sub-folders (and remove the ones left empty).</param>
/// <param name="LockedBy">Process names (without .exe): nothing is deleted while one of them runs.</param>
public sealed record CleanupTarget(string Name, string Path, int MinAgeDays, CleanupKind Kind = CleanupKind.Regular,
    string Pattern = "*", bool Recursive = true, string[]? LockedBy = null);

public static class CleanupTargets
{
    public static readonly IReadOnlyList<CleanupTarget> All =
    [
        new(global::NovaisBoost.Core.Strings.T("legacy.965f8a68d8445e10"), "%TEMP%", 2),
        new(global::NovaisBoost.Core.Strings.T("legacy.67d7792a3396e147"), @"%SystemRoot%\Temp", 2),
        new(global::NovaisBoost.Core.Strings.T("legacy.a3e18a95e57a029d"), @"%LOCALAPPDATA%\CrashDumps", 0),
        new("Minidumps antigos", @"%SystemRoot%\Minidump", 14),
        new(global::NovaisBoost.Core.Strings.T("legacy.182923546df36791"), @"%ProgramData%\Microsoft\Windows\WER\ReportArchive", 7),
        new(global::NovaisBoost.Core.Strings.T("legacy.7220cf320295d738"), @"%ProgramData%\Microsoft\Windows\WER\ReportQueue", 7),
        new(global::NovaisBoost.Core.Strings.T("legacy.9b5ffe11b4e3de45"), @"%ProgramFiles(x86)%\Steam\logs", 7),
        new(global::NovaisBoost.Core.Strings.T("legacy.41253288953d1012"), @"%ProgramFiles(x86)%\Steam\dumps", 0),
        new(global::NovaisBoost.Core.Strings.T("legacy.96a1225c9b32c6df"), @"%LOCALAPPDATA%\EpicGamesLauncher\Saved\Logs", 7),
        new(global::NovaisBoost.Core.Strings.T("legacy.c00ff8218a56a05a"), @"%LOCALAPPDATA%\Microsoft\Windows\Explorer", 0, Pattern: "thumbcache_*.db", Recursive: false),
        new(global::NovaisBoost.Core.Strings.T("legacy.e10f7082d1d836e9"), @"%LOCALAPPDATA%\Google\Chrome\User Data\Default\Cache\Cache_Data", 0, CleanupKind.Browser, LockedBy: ["chrome"]),
        new(global::NovaisBoost.Core.Strings.T("legacy.d807333209aac6a0"), @"%LOCALAPPDATA%\Microsoft\Edge\User Data\Default\Cache\Cache_Data", 0, CleanupKind.Browser, LockedBy: ["msedge"]),
        new(global::NovaisBoost.Core.Strings.T("legacy.df06cab9c8537d7c"), @"%LOCALAPPDATA%\BraveSoftware\Brave-Browser\User Data\Default\Cache\Cache_Data", 0, CleanupKind.Browser, LockedBy: ["brave"]),
        new(global::NovaisBoost.Core.Strings.T("legacy.6c3e98cecac229fe"), @"%LOCALAPPDATA%\Steam\htmlcache", 0, CleanupKind.Launcher, LockedBy: ["steam", "steamwebhelper"]),
        new(global::NovaisBoost.Core.Strings.T("legacy.35e33e4cabde6486"), @"%ProgramData%\Blizzard Entertainment\Battle.net\Cache", 0, CleanupKind.Launcher, LockedBy: ["Battle.net", "Agent"]),
        new(global::NovaisBoost.Core.Strings.T("legacy.b31c7bd3b83334ba"), @"%LOCALAPPDATA%\D3DSCache", 0, CleanupKind.ShaderCache),
        new(global::NovaisBoost.Core.Strings.T("legacy.83a8ec78980f4be1"), @"%LOCALAPPDATA%\NVIDIA\DXCache", 0, CleanupKind.ShaderCache),
        new(global::NovaisBoost.Core.Strings.T("legacy.50a0569147a65747"), @"%LOCALAPPDATA%\NVIDIA\GLCache", 0, CleanupKind.ShaderCache),
        new(global::NovaisBoost.Core.Strings.T("legacy.a823d4a157e25128"), @"%LOCALAPPDATA%\AMD\DxCache", 0, CleanupKind.ShaderCache)
    ];

    /// <summary>The Recycle Bin keeps items deleted for more than this many days only until the next weekly cleanup.</summary>
    public const int RecycleBinDays = 30;

    /// <summary>Targets a run uses: regular ones plus the opt-in browser and launcher caches.</summary>
    public static IReadOnlyList<CleanupTarget> Weekly(CleanupSettings settings) => All.Where(target => target.Kind switch
    {
        CleanupKind.Regular => true,
        CleanupKind.Browser => settings.Browsers,
        CleanupKind.Launcher => settings.Launchers,
        _ => false
    }).ToArray();

    /// <summary>True when a file of this age should be removed under the target's rule.</summary>
    public static bool IsExpired(CleanupTarget target, DateTime lastWriteUtc, DateTime nowUtc) =>
        nowUtc - lastWriteUtc >= TimeSpan.FromDays(target.MinAgeDays);
}
