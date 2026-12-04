using System.Runtime.InteropServices;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Read-only sources for <see cref="ManagedPc"/>; a fake replaces them in tests.</summary>
internal interface IManagedPcSource
{
    bool DomainJoined();
    /// <summary>Subkeys of HKLM\SYSTEM\CurrentControlSet\Control\CloudDomainJoin\JoinInfo (one per Entra ID join).</summary>
    IReadOnlyList<string> EntraJoins();
    IReadOnlyList<MdmEnrollment> Enrollments();
}

internal static class ManagedPcReader
{
    /// <summary>
    /// A failed read is logged and counts as not managed: blocking every PC whose registry cannot be read would
    /// stop the app for everyone on that failure, and Group Policy still wins over any change the app makes.
    /// </summary>
    public static ManagedPc Read(IManagedPcSource source, IActionLog log)
    {
        try
        {
            var managed = new ManagedPc(source.DomainJoined(), source.EntraJoins().Count > 0,
                ManagedPc.ActiveEnrollments(source.Enrollments()));
            if (managed.IsManaged)
                log.Info($"PC gerenciado ({string.Join(", ", managed.Sources)}): somente leitura.");
            return managed;
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or System.Security.SecurityException
            or InvalidOperationException or ExternalException)
        {
            log.Warning($"Não foi possível verificar domínio/MDM: {error.Message}");
            return ManagedPc.NotManaged with { ReadFailed = true };
        }
    }
}

internal sealed class WindowsManagedPcSource : IManagedPcSource
{
    public static readonly WindowsManagedPcSource Instance = new();
    private WindowsManagedPcSource() { }

    private const string JoinInfo = @"SYSTEM\CurrentControlSet\Control\CloudDomainJoin\JoinInfo";
    private const string EnrollmentsKey = @"SOFTWARE\Microsoft\Enrollments";
    private const int NetSetupDomainName = 3;

    public bool DomainJoined()
    {
        if (!OperatingSystem.IsWindows())
            return false;
        var result = NetGetJoinInformation(null, out var name, out var status);
        try { return result == 0 && status == NetSetupDomainName; }
        finally
        {
            if (name != 0)
                _ = NetApiBufferFree(name);
        }
    }

    public IReadOnlyList<string> EntraJoins()
    {
        if (!OperatingSystem.IsWindows())
            return [];
        using var key = Registry.LocalMachine.OpenSubKey(JoinInfo);
        return key?.GetSubKeyNames() ?? [];
    }

    public IReadOnlyList<MdmEnrollment> Enrollments()
    {
        if (!OperatingSystem.IsWindows())
            return [];
        using var root = Registry.LocalMachine.OpenSubKey(EnrollmentsKey);
        if (root is null)
            return [];
        var list = new List<MdmEnrollment>();
        foreach (var name in root.GetSubKeyNames())
        {
            using var item = root.OpenSubKey(name);
            if (item is null)
                continue;
            list.Add(new(item.GetValue("EnrollmentState") as int?, item.GetValue("ProviderID") as string));
        }
        return list;
    }

    [DllImport("netapi32.dll", CharSet = CharSet.Unicode)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int NetGetJoinInformation(string? server, out nint name, out int status);

    [DllImport("netapi32.dll")]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int NetApiBufferFree(nint buffer);
}
