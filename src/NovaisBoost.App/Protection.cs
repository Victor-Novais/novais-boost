using System.ComponentModel;
using System.Diagnostics;
using System.Net.Http;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using Microsoft.Win32;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal interface IBootProtectionSystem
{
    bool IsRegistered(ScheduleDefinition schedule);
    void Register(ScheduleDefinition schedule);
    void Remove(ScheduleDefinition schedule);
    IDisposable MountUser(string owner, IActionLog log);
    AppServices ForUser(string directory, string owner, IActionLog log);
    void Notify(string title, string message, IActionLog log);
}

internal sealed class WindowsBootProtectionSystem : IBootProtectionSystem
{
    public static readonly WindowsBootProtectionSystem Instance = new();

    private WindowsBootProtectionSystem() { }

    public bool IsRegistered(ScheduleDefinition schedule) => TaskSchedulerService.IsRegistered(schedule);
    public void Register(ScheduleDefinition schedule) => TaskSchedulerService.Register(schedule);
    public void Remove(ScheduleDefinition schedule) => TaskSchedulerService.Remove(schedule);
    public IDisposable MountUser(string owner, IActionLog log) => UserHive.Mount(owner, log, WindowsUserHiveSystem.Instance);
    public AppServices ForUser(string directory, string owner, IActionLog log) => AppServices.Create(directory, log, owner, userSid: owner);
    public void Notify(string title, string message, IActionLog log) => Notifier.Show(title, message, log);
}

/// <summary>20.4: arms the boot counter after changes that need a restart, and runs the two halves of the check.</summary>
internal static class BootProtection
{
    public static void Arm(AppServices app, string owner)
    {
        BootGuard.Save(app.DataDirectory, new BootGuardState(owner, DateTimeOffset.Now));
        app.BootSystem.Register(Schedules.BootGuard);
        app.BootSystem.Register(Schedules.BootConfirm);
        app.Log.Info("Proteção depois do reinício armada: se o Windows não chegar à área de trabalho 2 vezes seguidas, tudo é desfeito.");
    }

    /// <summary>Startup task (SYSTEM). Returns the exit code.</summary>
    public static int OnBoot(string dataDirectory, IActionLog log, IBootProtectionSystem? system = null)
    {
        if (BootGuard.Load(dataDirectory) is not { } state)
            return 0;
        var (next, decision) = BootGuard.OnBoot(state);
        BootGuard.Save(dataDirectory, next);
        if (decision != BootDecision.Revert)
        {
            log.Info($"Proteção depois do reinício: boot {next.Attempts} de {BootGuard.MaxFailedBoots} sem confirmação.");
            return 0;
        }
        log.Warning("Proteção depois do reinício: o Windows não chegou à área de trabalho em 2 boots seguidos. Desfazendo tudo.");
        system ??= WindowsBootProtectionSystem.Instance;
        try
        {
            using var hive = system.MountUser(state.Owner, log);
            var app = system.ForUser(dataDirectory, state.Owner, log);
            app.Engine.RevertAll(dryRun: false);
            log.Warning("Proteção depois do reinício: Reverter tudo concluído. Reinicie o PC.");
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            // Whatever is left (apps from the Store, values of the user profile) is finished at the next logon.
            log.Error($"Proteção depois do reinício: a reversão ficou pendente para o próximo logon: {error.Message}");
        }
        return 0;
    }

    /// <summary>Logon task (owner). The PC reached the desktop: disarm, and finish a revert the boot task left pending.</summary>
    public static int OnLogon(AppServices app)
    {
        var state = BootGuard.Load(app.DataDirectory);
        if (state?.Triggered == true)
        {
            try
            {
                if (app.Snapshots.GetActive() is not null)
                    app.Engine.RevertAll(dryRun: false);
                app.BootSystem.Notify(global::NovaisBoost.Core.Strings.T("legacy.a75c4dcf1a1633ae"), global::NovaisBoost.Core.Strings.T("legacy.8d2f26841f972881"), app.Log);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                app.Log.Error($"Proteção: não foi possível concluir Reverter tudo no logon: {error.Message}. Use o menu [8].");
                app.BootSystem.Notify(global::NovaisBoost.Core.Strings.T("legacy.a75c4dcf1a1633ae"), global::NovaisBoost.Core.Strings.T("legacy.7867727a032fd96e"), app.Log);
                return 1;
            }
        }
        Disarm(app.DataDirectory, app.Log, app.BootSystem);
        return 0;
    }

    private static void Disarm(string dataDirectory, IActionLog log, IBootProtectionSystem system)
    {
        BootGuard.Clear(dataDirectory);
        foreach (var schedule in new[] { Schedules.BootGuard, Schedules.BootConfirm })
            try
            {
                system.Remove(schedule);
            }
            catch (Win32Exception)
            {
                // Already gone.
            }
        log.Info("Proteção depois do reinício desligada: o PC iniciou normalmente.");
    }
}

internal interface IUserHiveSystem
{
    bool IsLoaded(string sid);
    string? ProfileFolder(string sid);
    void EnablePrivilege(string name);
    int Load(string sid, string file);
    void Unload(string sid);
}

/// <summary>Loads the owner's NTUSER.DAT under HKEY_USERS\&lt;sid&gt; when nobody is logged on (SYSTEM at boot).</summary>
internal sealed class UserHive : IDisposable
{
    private readonly IUserHiveSystem _system;
    private readonly string? _mounted;

    private UserHive(IUserHiveSystem system, string? mounted)
    {
        _system = system;
        _mounted = mounted;
    }

    public static UserHive Mount(string sid, IActionLog log, IUserHiveSystem system)
    {
        if (system.IsLoaded(sid))
            return new UserHive(system, null);
        var folder = system.ProfileFolder(sid);
        if (folder is null)
            return new UserHive(system, null);
        system.EnablePrivilege("SeRestorePrivilege");
        system.EnablePrivilege("SeBackupPrivilege");
        var result = system.Load(sid, Path.Combine(Environment.ExpandEnvironmentVariables(folder), "NTUSER.DAT"));
        if (result != 0)
        {
            log.Warning($"Não foi possível carregar o perfil do usuário (erro {result}); valores do usuário ficam para o próximo logon.");
            return new UserHive(system, null);
        }
        return new UserHive(system, sid);
    }

    public void Dispose()
    {
        if (_mounted is not null)
            _system.Unload(_mounted);
    }
}

internal sealed partial class WindowsUserHiveSystem : IUserHiveSystem
{
    public static readonly WindowsUserHiveSystem Instance = new();
    private static readonly IntPtr Users = new(unchecked((int)0x80000003)); // HKEY_USERS
    private WindowsUserHiveSystem() { }

    public bool IsLoaded(string sid)
    {
        using var loaded = Registry.Users.OpenSubKey(sid);
        return loaded is not null;
    }

    public string? ProfileFolder(string sid)
    {
        using var profile = Registry.LocalMachine.OpenSubKey($@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\ProfileList\{sid}");
        return profile?.GetValue("ProfileImagePath") as string;
    }

    public int Load(string sid, string file) => RegLoadKeyW(Users, sid, file);

    public void Unload(string sid)
    {
        GC.Collect();
        GC.WaitForPendingFinalizers();
        _ = RegUnLoadKeyW(Users, sid);
    }

    public void EnablePrivilege(string name)
    {
        if (!OpenProcessToken(Process.GetCurrentProcess().Handle, 0x0020 | 0x0008, out var token))
            return;
        try
        {
            if (!LookupPrivilegeValueW(null, name, out var luid))
                return;
            var privileges = new TokenPrivileges { Count = 1, Luid = luid, Attributes = 0x2 };
            AdjustTokenPrivileges(token, false, ref privileges, 0, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            CloseHandle(token);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TokenPrivileges
    {
        public uint Count;
        public long Luid;
        public uint Attributes;
    }

    [LibraryImport("advapi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegLoadKeyW(IntPtr key, string subKey, string file);

    [LibraryImport("advapi32.dll", StringMarshalling = StringMarshalling.Utf16)]
    private static partial int RegUnLoadKeyW(IntPtr key, string subKey);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

    [LibraryImport("advapi32.dll", StringMarshalling = StringMarshalling.Utf16, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LookupPrivilegeValueW(string? system, string name, out long luid);

    [LibraryImport("advapi32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool AdjustTokenPrivileges(IntPtr token, [MarshalAs(UnmanagedType.Bool)] bool disableAll, ref TokenPrivileges state,
        uint length, IntPtr previous, IntPtr returned);

    [LibraryImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool CloseHandle(IntPtr handle);
}

internal interface IUpdateSystem
{
    string? CurrentExecutable { get; }
    string FetchManifest(string url);
    byte[] Download(string url);
    string? Publisher(string file);
    bool IsTrusted(string file);
}

internal interface IUpdateFileSystem
{
    bool Exists(string path);
    void WriteAllBytes(string path, byte[] bytes);
    void Delete(string path);
    void Move(string source, string destination, bool overwrite = false);
}

internal sealed class UpdateFileSystem : IUpdateFileSystem
{
    public static readonly UpdateFileSystem Instance = new();
    private UpdateFileSystem() { }

    public bool Exists(string path) => File.Exists(path);
    public void WriteAllBytes(string path, byte[] bytes) => File.WriteAllBytes(path, bytes);
    public void Delete(string path) => File.Delete(path);
    public void Move(string source, string destination, bool overwrite = false)
    {
        if (overwrite)
            File.Move(source, destination, overwrite: true);
        else
            File.Move(source, destination);
    }
}

/// <summary>
/// 20.3: checks releases/latest.json, downloads the new exe, checks SHA256 and Authenticode (same publisher as the running exe)
/// and swaps it in place. The previous exe is kept as "NOVAIS boost.anterior.exe" for --voltar-versao.
/// </summary>
internal sealed class Updater(IUpdateSystem system, string? manifestUrl = null, IUpdateFileSystem? fileSystem = null)
{
    private const string PreviousName = "NOVAIS boost.anterior.exe";
    private readonly IUpdateFileSystem _files = fileSystem ?? UpdateFileSystem.Instance;

    public UpdateManifest? Check(IActionLog log)
    {
        try
        {
            var url = manifestUrl ?? Updates.ManifestUrl;
            var manifest = Updates.Parse(system.FetchManifest(url), url);
            return Updates.IsNewer(Program.Version, manifest.Version) ? manifest : null;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or InvalidDataException or System.Text.Json.JsonException)
        {
            log.Info($"Atualização: não foi possível verificar ({error.Message}).");
            return null;
        }
    }

    public void Install(UpdateManifest manifest, IActionLog log)
    {
        var current = system.CurrentExecutable ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.8438e28821ab2a5f"));
        if (!string.Equals(Path.GetExtension(current), ".exe", StringComparison.OrdinalIgnoreCase) ||
            Path.GetFileNameWithoutExtension(current).Equals("dotnet", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.3c2def5fa1c317d7"));
        var folder = Path.GetDirectoryName(current)!;
        var download = Path.Combine(folder, "NOVAIS boost.novo.exe");

        var bytes = system.Download(manifest.Url);
        if (!Updates.HashMatches(bytes, manifest.Sha256))
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.da5b4839b8bdb1f6"));
        _files.WriteAllBytes(download, bytes);
        try
        {
            if (!system.IsTrusted(download))
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.0ec1fef0c106a0ef"));
            if (system.Publisher(current) is not { } publisher || !string.Equals(publisher, system.Publisher(download), StringComparison.Ordinal))
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.b6e644bbdb169b2b"));
            var previous = Path.Combine(folder, PreviousName);
            _files.Delete(previous);
            _files.Move(current, previous);   // Windows lets a running exe be renamed.
            try
            {
                _files.Move(download, current);
            }
            catch (Exception error) when (error is IOException or UnauthorizedAccessException)
            {
                _files.Move(previous, current, overwrite: true);   // never leave the user without a working exe
                log.Warning($"Atualização cancelada: não foi possível colocar a nova versão ({error.Message}). A versão atual foi mantida.");
                throw;
            }
            log.Info($"Atualizado para {manifest.Version}. Versão anterior guardada em {previous}.");
        }
        finally
        {
            _files.Delete(download);
        }
    }

    /// <summary>--voltar-versao: swaps the current exe with the one kept by the last update.</summary>
    public bool Rollback(IActionLog log)
    {
        var current = system.CurrentExecutable!;
        var previous = Path.Combine(Path.GetDirectoryName(current)!, PreviousName);
        if (!_files.Exists(previous))
            return false;
        var swap = current + ".troca";
        _files.Move(current, swap);
        _files.Move(previous, current);
        _files.Move(swap, previous);
        log.Info("Versão anterior restaurada (--voltar-versao).");
        return true;
    }
}

internal sealed partial class WindowsUpdateSystem : IUpdateSystem
{
    public static readonly WindowsUpdateSystem Instance = new();
    private WindowsUpdateSystem() { }

    public string? CurrentExecutable => Environment.ProcessPath;

    public string FetchManifest(string url)
    {
        using var http = Client(TimeSpan.FromSeconds(6));
        return http.GetStringAsync(url).GetAwaiter().GetResult();
    }

    public byte[] Download(string url)
    {
        using var http = Client(TimeSpan.FromMinutes(5));
        return http.GetByteArrayAsync(url).GetAwaiter().GetResult();
    }

    private static HttpClient Client(TimeSpan timeout)
    {
        var http = new HttpClient { Timeout = timeout };
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"NOVAIS-boost/{Program.Version}");
        return http;
    }

    public string? Publisher(string file)
    {
        try
        {
#pragma warning disable SYSLIB0057 // The signer certificate of a signed PE file; X509CertificateLoader does not read Authenticode.
            return X509Certificate.CreateFromSignedFile(file).Subject;
#pragma warning restore SYSLIB0057
        }
        catch (System.Security.Cryptography.CryptographicException)
        {
            return null;
        }
    }

    /// <summary>WinVerifyTrust with WINTRUST_ACTION_GENERIC_VERIFY_V2, no UI, whole chain revocation check.</summary>
    public bool IsTrusted(string file)
    {
        var path = Marshal.StringToCoTaskMemUni(file);
        var fileInfo = Marshal.AllocHGlobal(32);
        var data = Marshal.AllocHGlobal(96);
        try
        {
            for (var offset = 0; offset < 32; offset++) Marshal.WriteByte(fileInfo, offset, 0);
            for (var offset = 0; offset < 96; offset++) Marshal.WriteByte(data, offset, 0);
            Marshal.WriteInt32(fileInfo, 0, 32);           // WINTRUST_FILE_INFO.cbStruct
            Marshal.WriteIntPtr(fileInfo, 8, path);        // pcwszFilePath
            Marshal.WriteInt32(data, 0, 88);               // WINTRUST_DATA.cbStruct (x64)
            Marshal.WriteInt32(data, 24, 2);               // dwUIChoice = WTD_UI_NONE
            Marshal.WriteInt32(data, 28, 0x1);             // fdwRevocationChecks = WTD_REVOKE_WHOLECHAIN
            Marshal.WriteInt32(data, 32, 1);               // dwUnionChoice = WTD_CHOICE_FILE
            Marshal.WriteIntPtr(data, 40, fileInfo);       // pFile
            Marshal.WriteInt32(data, 48, 1);               // dwStateAction = WTD_STATEACTION_VERIFY
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE");
            var result = WinVerifyTrust(new IntPtr(-1), ref action, data);
            Marshal.WriteInt32(data, 48, 2);               // WTD_STATEACTION_CLOSE
            WinVerifyTrust(new IntPtr(-1), ref action, data);
            return result == 0;
        }
        finally
        {
            Marshal.FreeHGlobal(data);
            Marshal.FreeHGlobal(fileInfo);
            Marshal.FreeCoTaskMem(path);
        }
    }

    [LibraryImport("wintrust.dll")]
    private static partial int WinVerifyTrust(IntPtr window, ref Guid action, IntPtr data);
}

/// <summary>20.7: opt-in error report. Saved locally always; sent only with an endpoint configured.</summary>
internal static class ErrorReporter
{
    public static void Report(Exception error, string? dataDirectory)
    {
        if (dataDirectory is null)
            return;
        var settings = AppSettings.Load(dataDirectory, new NullLog()).ErrorReportsOrDefault;
        if (!settings.Enabled)
            return;
        var report = ErrorReports.Create(error, Program.Version, Environment.OSVersion.Version.Build.ToString(System.Globalization.CultureInfo.InvariantCulture),
            DateTimeOffset.Now, Environment.UserName, Environment.MachineName);
        var json = ErrorReports.ToJson(report);
        var folder = Path.Combine(dataDirectory, "reports", "errors");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, $"erro-{DateTime.Now:yyyyMMdd-HHmmss}.json"), json);
        if (settings.Endpoint is null || BetaInvitation.IsLegacyAppsScriptEndpoint(settings.Endpoint))
            return;
        try
        {
            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
            http.PostAsync(settings.Endpoint, new StringContent(json, Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
        }
        catch (Exception sendError) when (sendError is HttpRequestException or TaskCanceledException)
        {
            // Kept on disk; nothing else to do.
        }
    }
}

/// <summary>20.8: undoes everything and removes what NOVAIS boost left on the PC.</summary>
internal interface IUninstallSystem
{
    void RemoveScheduleFolder();
    int DeleteOwnProfiles();
    bool OwnPlanInstalled();
    Guid? ActivePlan();
    void DeleteOwnPlan();
    void ClearNotificationRegistration();
    void DeleteDataAfterExit(string directory);
}

internal sealed class WindowsUninstallSystem : IUninstallSystem
{
    public static readonly WindowsUninstallSystem Instance = new();
    private WindowsUninstallSystem() { }

    public void RemoveScheduleFolder() => WindowsCommand.Run("schtasks.exe", "/delete", "/tn", Schedules.Folder.TrimEnd('\\'), "/f");
    public int DeleteOwnProfiles() => NvidiaDrs.DeleteOwnProfiles();
    public bool OwnPlanInstalled() => PowerPlans.NovaisPlanInstalled();
    public Guid? ActivePlan() => PowerPlans.Active();
    public void DeleteOwnPlan() => WindowsCommand.Run("powercfg.exe", "/delete", PowerPlans.Novais.ToString("D"));
    public void ClearNotificationRegistration() =>
        Registry.CurrentUser.DeleteSubKeyTree(@"Software\Classes\AppUserModelId\NovaisBoost.App", throwOnMissingSubKey: false);
    public void DeleteDataAfterExit(string directory)
    {
        var script = $"/c timeout /t 3 /nobreak >nul & rmdir /s /q \"{directory}\"";
        Process.Start(new ProcessStartInfo(Path.Combine(Environment.SystemDirectory, "cmd.exe"), script) { CreateNoWindow = true, UseShellExecute = false });
    }
}

internal static class Uninstaller
{
    public static void Run(AppServices app, Func<string, bool> confirm)
    {
        if (app.Snapshots.GetActive() is not null && confirm(global::NovaisBoost.Core.Strings.T("legacy.5cb08942b6011228")))
            app.Engine.RevertAll(dryRun: false);

        var system = app.UninstallSystem;
        foreach (var schedule in Schedules.All.Append(Schedules.BootGuard).Append(Schedules.BootConfirm))
            if (app.BootSystem.IsRegistered(schedule))
                app.BootSystem.Remove(schedule);
        try
        {
            system.RemoveScheduleFolder();
        }
        catch (Win32Exception)
        {
            // The folder is removed with its last task on most builds.
        }
        try
        {
            var profiles = system.DeleteOwnProfiles();
            if (profiles > 0)
            {
                var message = global::NovaisBoost.Core.Strings.T("uninstall.removedNvidiaProfiles", profiles);
                AnsiConsole.MarkupLine($"[grey]{message}[/]");
            }
        }
        catch (Exception error) when (error is InvalidOperationException or DllNotFoundException)
        {
            app.Log.Warning($"Desinstalação: perfis NVIDIA não verificados: {error.Message}");
        }
        if (system.OwnPlanInstalled() && system.ActivePlan() != PowerPlans.Novais)
            system.DeleteOwnPlan();
        system.ClearNotificationRegistration();
        BootGuard.Clear(app.DataDirectory);
        app.Log.Info("Desinstalação: tarefas, perfis próprios, plano de energia e registro de notificações removidos.");

        if (confirm(global::NovaisBoost.Core.Strings.T("legacy.149f6125e8a63923", ((object?)(app.DataDirectory) ?? string.Empty))))
        {
            AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.33752064e7c4504c"));
            system.DeleteDataAfterExit(app.DataDirectory!);
        }
        AnsiConsole.MarkupLine(global::NovaisBoost.Core.Strings.T("legacy.18eed32fc77357d9"));
    }
}
