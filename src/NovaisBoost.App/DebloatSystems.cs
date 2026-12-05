using System.Security.Principal;
using Microsoft.Win32;
using NovaisBoost.Core;
using Windows.Management.Deployment;

namespace NovaisBoost.App;

internal sealed record StorePackage(string Name, string FullName, Func<bool> IsSystemComponent);

internal interface IStorePackageSystem
{
    IEnumerable<StorePackage> PackagesForCurrentUser();
    (Exception? Error, string Text) Remove(string fullName);
    string? WingetPath();
    void RunWinget(string path, params string[] arguments);
}

/// <summary>Portable fallback used by Core/App tests on non-Windows hosts.</summary>
internal sealed class UnsupportedStorePackageSystem : IStorePackageSystem
{
    public IEnumerable<StorePackage> PackagesForCurrentUser() => [];
    public (Exception? Error, string Text) Remove(string fullName) =>
        (new PlatformNotSupportedException("Microsoft Store packages require Windows."), "Microsoft Store packages require Windows.");
    public string? WingetPath() => null;
    public void RunWinget(string path, params string[] arguments) => throw new PlatformNotSupportedException("winget requires Windows.");
}

internal sealed class WindowsStorePackageSystem : IStorePackageSystem
{
    private readonly PackageManager _manager = new();

    public IEnumerable<StorePackage> PackagesForCurrentUser()
    {
        using var identity = WindowsIdentity.GetCurrent();
        foreach (var package in _manager.FindPackagesForUser(identity.User?.Value ?? string.Empty))
            yield return new StorePackage(package.Id.Name, package.Id.FullName,
                () => package.IsFramework || package.SignatureKind == global::Windows.ApplicationModel.PackageSignatureKind.System);
    }

    public (Exception? Error, string Text) Remove(string fullName)
    {
        // Current user only: no RemovalOptions.RemoveForAllUsers, provisioned packages stay.
        var result = _manager.RemovePackageAsync(fullName).AsTask().GetAwaiter().GetResult();
        return result.ExtendedErrorCode is { } error ? (error, result.ErrorText) : (null, "");
    }

    public string? WingetPath()
    {
        var path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Microsoft", "WindowsApps", "winget.exe");
        return File.Exists(path) ? path : null;
    }

    public void RunWinget(string path, params string[] arguments) => WindowsCommand.Run(TimeSpan.FromMinutes(10), path, arguments);
}

/// <summary>18.1: Store apps of the current user through PackageManager; reinstall through winget (msstore source).</summary>
internal sealed class WindowsAppxPackages(IActionLog log, IStorePackageSystem system) : IAppxPackages
{
    private Dictionary<string, StorePackage>? _installed;

    public bool IsInstalled(string name) => Find(name) is not null;

    public void Remove(string name)
    {
        var package = Find(name) ?? throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.c695d6a75e7cb913", ((object?)(name) ?? string.Empty)));
        if (package.IsSystemComponent())
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.b9f36c09b36c86de", ((object?)(name) ?? string.Empty)));
        var (error, text) = system.Remove(package.FullName);
        if (error is not null)
            throw new InvalidOperationException($"O Windows recusou remover {name}: {text} (0x{error.HResult:X8}).");
        _installed = null;
        log.Info($"App da Store removido para a conta atual: {package.FullName}.");
    }

    public void Install(string name, string storeId)
    {
        var winget = system.WingetPath();
        if (winget is null)
            throw new InvalidOperationException(
                global::NovaisBoost.Core.Strings.T("legacy.fe8d8d2b815b8186", ((object?)(name) ?? string.Empty)));
        try
        {
            system.RunWinget(winget, "install", "--id", storeId, "--source", "msstore", "--exact",
                "--accept-package-agreements", "--accept-source-agreements", "--silent", "--disable-interactivity");
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or TimeoutException)
        {
            throw new InvalidOperationException(
                global::NovaisBoost.Core.Strings.T("legacy.11dc2472827d5eb5", ((object?)(name) ?? string.Empty), ((object?)(error.Message) ?? string.Empty)), error);
        }
        _installed = null;
        if (Find(name) is null)
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.c86511dd71940744", ((object?)(name) ?? string.Empty)));
        log.Info($"App da Store reinstalado: {name} ({storeId}).");
    }

    /// <summary>The package list is read once and kept until something is removed or installed (it is slow to enumerate).</summary>
    private StorePackage? Find(string name)
    {
        _installed ??= system.PackagesForCurrentUser().GroupBy(package => package.Name, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First(), StringComparer.OrdinalIgnoreCase);
        return _installed.GetValueOrDefault(name);
    }
}

internal interface ISystemFeatureCommands
{
    object? ReadHibernation();
    void SetHibernation(bool enabled);
    string PowerShell(string command);
}

internal sealed class WindowsSystemFeatureCommands : ISystemFeatureCommands
{
    public static readonly WindowsSystemFeatureCommands Instance = new();
    private const string PowerKey = @"SYSTEM\CurrentControlSet\Control\Power";
    private WindowsSystemFeatureCommands() { }

    public object? ReadHibernation()
    {
        using var key = Registry.LocalMachine.OpenSubKey(PowerKey);
        return key?.GetValue("HibernateEnabled") ?? key?.GetValue("HibernateEnabledDefault");
    }

    public void SetHibernation(bool enabled) => WindowsCommand.Run("powercfg.exe", "/hibernate", enabled ? "on" : "off");

    public string PowerShell(string command) =>
        WindowsCommand.Run(TimeSpan.FromSeconds(30), Path.Combine(Environment.SystemDirectory, @"WindowsPowerShell\v1.0\powershell.exe"),
            "-NoProfile", "-NonInteractive", "-ExecutionPolicy", "Bypass", "-Command", command);
}

/// <summary>18.7 hibernation (powercfg) and 18.9 memory compression (MMAgent, needs the SysMain service running).</summary>
internal sealed class WindowsSystemFeatures(ISystemFeatureCommands system) : ISystemFeatures
{
    public bool? IsEnabled(SystemFeature feature) => feature switch
    {
        SystemFeature.Hibernation => system.ReadHibernation() is int value ? value != 0 : null,
        SystemFeature.MemoryCompression => ReadMemoryCompression(),
        _ => null
    };

    public void Set(SystemFeature feature, bool enabled)
    {
        switch (feature)
        {
            case SystemFeature.Hibernation:
                system.SetHibernation(enabled);
                break;
            case SystemFeature.MemoryCompression:
                try
                {
                    system.PowerShell($"{(enabled ? "Enable" : "Disable")}-MMAgent -MemoryCompression -ErrorAction Stop");
                }
                catch (System.ComponentModel.Win32Exception error)
                {
                    throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.1706a8b467683dd9") +
                        global::NovaisBoost.Core.Strings.T("legacy.a12deff270a8490e"), error);
                }
                break;
            default:
                throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.96d0f77d12b303cc", ((object?)(feature) ?? string.Empty)));
        }
    }

    /// <summary>The hiberfil.sys size, shown at review; null when it does not exist.</summary>
    public static long? HiberfilBytes()
    {
        try
        {
            var file = new FileInfo(Path.Combine(Path.GetPathRoot(Environment.SystemDirectory) ?? @"C:\", "hiberfil.sys"));
            return file.Exists ? file.Length : null;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    private bool? ReadMemoryCompression()
    {
        try
        {
            return system.PowerShell("(Get-MMAgent -ErrorAction Stop).MemoryCompression").Trim() switch
            {
                "True" => true,
                "False" => false,
                _ => null
            };
        }
        catch (Exception error) when (error is System.ComponentModel.Win32Exception or TimeoutException)
        {
            return null;
        }
    }

}

/// <summary>F18 tweaks that depend on what is installed on this PC.</summary>
internal static class DebloatTweaks
{
    public static IEnumerable<TweakDefinition> Generate(IActionLog log, IAppxPackages appx, IServiceController services)
    {
        var tweaks = new List<TweakDefinition>();
        void Add(string name, Func<IEnumerable<TweakDefinition?>> build)
        {
            try
            {
                tweaks.AddRange(build().OfType<TweakDefinition>());
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Warning($"Ajuste de debloat '{name}' indisponível: {error.Message}");
            }
        }

        Add("appx", () => DataCatalog.AppxBloat().Where(entry => appx.IsInstalled(entry.Name)).Select(Debloat.AppxTweak));
        Add("oem", () => [Debloat.OemTweak(DataCatalog.OemBloat(), name => services.GetStartup(name) is not null)]);
        Add("startup", () =>
        {
            using var task = Registry.CurrentUser.OpenSubKey(Debloat.TeamsStartupTaskKey);
            var entries = StartupApps.List().Where(entry => entry.Enabled)
                .Select(entry => new StartupApproval(entry.Hive, entry.ApprovedKey, entry.Name, entry.Command));
            return [Debloat.StartupTweak(entries, task is not null)];
        });
        Add("hibernation", () => [Debloat.HibernationTweak(WindowsSystemFeatures.HiberfilBytes())]);
        return tweaks;
    }
}
