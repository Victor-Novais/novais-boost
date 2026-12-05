using System.Globalization;
using System.Security.AccessControl;
using System.Security.Principal;
using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record StoragePermissions(string? Owner, bool Protected, IReadOnlyList<string> AllowedAccounts);

internal interface IStorageFolder
{
    string FullPath { get; }
    bool Exists { get; }
    void CreateRestricted(IReadOnlyList<string> accounts);
    bool IsRedirected();
    StoragePermissions ReadPermissions();
}

internal static class AppStorage
{
    private static readonly string[] TrustedAccounts = ["S-1-5-32-544", "S-1-5-18"]; // Administrators and SYSTEM.

    public static string DefaultDirectory => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "NOVAIS boost");

    public static string Open() => Open(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),
        path => new WindowsStorageFolder(new DirectoryInfo(path)));

    internal static string Open(string commonData, Func<string, IStorageFolder> openFolder)
    {
        if (string.IsNullOrWhiteSpace(commonData))
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.0a9cc52ae8d22e22"));

        var root = openFolder(Path.Combine(commonData, "NOVAIS boost"));
        if (!root.Exists)
            root.CreateRestricted(TrustedAccounts);
        if (root.IsRedirected())
            throw new UnauthorizedAccessException(global::NovaisBoost.Core.Strings.T("legacy.faa867f5ce538603", ((object?)(root.FullPath) ?? string.Empty)));
        var permissions = root.ReadPermissions();
        if (!TrustedAccounts.Contains(permissions.Owner, StringComparer.Ordinal) || !permissions.Protected ||
            permissions.AllowedAccounts.Any(account => !TrustedAccounts.Contains(account, StringComparer.Ordinal)))
            throw new UnauthorizedAccessException(global::NovaisBoost.Core.Strings.T("legacy.59e1a39bcec87627", ((object?)(root.FullPath) ?? string.Empty)));
        return root.FullPath;
    }
}

internal sealed class WindowsStorageFolder(DirectoryInfo root) : IStorageFolder
{
    public string FullPath => root.FullName;
    public bool Exists => root.Exists;

    public void CreateRestricted(IReadOnlyList<string> accounts)
    {
        var identities = accounts.Select(account => new SecurityIdentifier(account)).ToArray();
        var security = new DirectorySecurity();
        security.SetOwner(identities[0]);
        security.SetAccessRuleProtection(isProtected: true, preserveInheritance: false);
        const InheritanceFlags inheritance = InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit;
        foreach (var account in identities)
            security.AddAccessRule(new FileSystemAccessRule(account, FileSystemRights.FullControl,
                inheritance, PropagationFlags.None, AccessControlType.Allow));
        root.Create(security);
    }

    public bool IsRedirected()
    {
        root.Refresh();
        return (root.Attributes & FileAttributes.ReparsePoint) != 0;
    }

    public StoragePermissions ReadPermissions()
    {
        var acl = root.GetAccessControl(AccessControlSections.Owner | AccessControlSections.Access);
        var owner = acl.GetOwner(typeof(SecurityIdentifier)) as SecurityIdentifier;
        var allowed = acl.GetAccessRules(true, true, typeof(SecurityIdentifier)).OfType<FileSystemAccessRule>()
            .Where(rule => rule.AccessControlType == AccessControlType.Allow).Select(rule => rule.IdentityReference.Value).ToArray();
        return new StoragePermissions(owner?.Value, acl.AreAccessRulesProtected, allowed);
    }
}

internal sealed class DailyLog(string dataDirectory) : IActionLog
{
    private readonly string _directory = Path.Combine(dataDirectory, "logs");

    public void Info(string message) => Write("INFO", message);
    public void Warning(string message) => Write("AVISO", message);
    public void Error(string message) => Write("ERRO", message);

    private void Write(string level, string message)
    {
        Directory.CreateDirectory(_directory);
        var now = DateTimeOffset.Now;
        var path = Path.Combine(_directory, now.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) + ".log");
        var line = $"{now:yyyy-MM-dd HH:mm:ss zzz} [{level}] {message.ReplaceLineEndings(" ")}{Environment.NewLine}";
        for (var attempt = 0; ; attempt++)
        {
            try
            {
                File.AppendAllText(path, line, Encoding.UTF8);
                return;
            }
            catch (IOException error) when ((error.HResult & 0xFFFF) == 32 && attempt < 8)
            {
                Thread.Sleep(25);
            }
        }
    }
}
