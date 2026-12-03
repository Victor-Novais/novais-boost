using System.Globalization;
using System.Management;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class Wmi
{
    // EnumerationOptions.Timeout does not bound connecting to the provider or the whole enumeration.
    public static T Within<T>(Func<T> read, TimeSpan timeout, CancellationToken cancellation = default) =>
        Task.Run(read, cancellation).WaitAsync(timeout, cancellation).GetAwaiter().GetResult();

    public static T[] QueryPerformance<T>(string query, Func<ManagementBaseObject, T> select, CancellationToken cancellation)
    {
        var timeout = TimeSpan.FromSeconds(2);
        try
        {
            var rows = Within(() => Query(query, select, timeout: timeout), timeout, cancellation);
            return rows.Length > 0 ? rows : throw new InvalidOperationException(Strings.T("memory.perfUnavailable"));
        }
        catch (Exception error) when (error is TimeoutException or ManagementException or System.Runtime.InteropServices.COMException or UnauthorizedAccessException)
        {
            throw new InvalidOperationException(Strings.T("memory.perfUnavailable"), error);
        }
    }

    public static T[] Query<T>(string query, Func<ManagementBaseObject, T> select, string scope = @"root\cimv2", TimeSpan? timeout = null)
    {
        using var searcher = new ManagementObjectSearcher(new ManagementScope(scope), new ObjectQuery(query), new System.Management.EnumerationOptions
        {
            Timeout = timeout ?? TimeSpan.FromSeconds(5), ReturnImmediately = true, Rewindable = false
        });
        using var results = searcher.Get();
        var values = new List<T>();
        foreach (ManagementBaseObject item in results)
        {
            using (item)
                values.Add(select(item));
        }
        return values.ToArray();
    }
}

internal sealed record WindowsRestorePoint(long SequenceNumber, DateTime Created, string Description);

internal interface IWindowsRestorePointSystem
{
    TimeSpan Frequency();
    WindowsRestorePoint[] ReadPoints();
    uint Request(string description);
    DateTime LocalTime();
}

internal sealed class WindowsRestorePoints(IWindowsRestorePointSystem system) : IRestorePointProvider
{
    private const string RestorePointDescription = "NOVAIS boost";
    private const int ServiceDisabled = 1058;

    public WindowsRestorePoints() : this(new WindowsRestorePointSystem()) { }

    public RestorePoint Ensure()
    {
        var frequency = system.Frequency();
        var before = system.ReadPoints();
        var code = system.Request(RestorePointDescription);
        if (code == ServiceDisabled || code == 0x80070422)
            throw new SystemProtectionDisabledException();
        if (code != 0)
            throw new InvalidOperationException($"Falha ao solicitar o ponto de restauração (código 0x{code:X8}).");

        var after = system.ReadPoints().OrderByDescending(point => point.Created).ToArray();
        var created = Array.Find(after, point => point.Description == RestorePointDescription &&
            before.All(old => old.SequenceNumber != point.SequenceNumber));
        if (created is not null)
            return new RestorePoint(created.SequenceNumber, false);

        var now = system.LocalTime();
        var recent = Array.Find(after, point => point.Created <= now && now - point.Created < frequency);
        if (recent is not null)
            return new RestorePoint(recent.SequenceNumber, true);
        if (after.Length == 0)
            throw new SystemProtectionDisabledException();
        throw new InvalidOperationException("O Windows não confirmou um ponto de restauração utilizável. Verifique a Proteção do Sistema.");
    }
}

internal sealed class WindowsRestorePointSystem : IWindowsRestorePointSystem
{
    private const string Scope = @"root\default";
    private const int ModifySettings = 12;
    private const int BeginSystemChange = 100;

    public DateTime LocalTime() => DateTime.Now;

    public TimeSpan Frequency()
    {
        using var root = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64);
        using var key = root.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore");
        return TimeSpan.FromMinutes(key?.GetValue("SystemRestorePointCreationFrequency") is int value
            ? unchecked((uint)value) : 1_440u);
    }

    public WindowsRestorePoint[] ReadPoints() => Wmi.Query(
        "SELECT SequenceNumber, CreationTime, Description FROM SystemRestore",
        item => new WindowsRestorePoint(Convert.ToInt64(item["SequenceNumber"], CultureInfo.InvariantCulture),
            ManagementDateTimeConverter.ToDateTime((string)item["CreationTime"]),
            (string)item["Description"]), Scope);

    public uint Request(string description)
    {
        using var systemRestore = new ManagementClass(Scope, "SystemRestore", null);
        using var parameters = systemRestore.GetMethodParameters("CreateRestorePoint");
        parameters["Description"] = description;
        parameters["RestorePointType"] = (uint)ModifySettings;
        parameters["EventType"] = (uint)BeginSystemChange;
        using var result = systemRestore.InvokeMethod("CreateRestorePoint", parameters, null);
        return Convert.ToUInt32(result?["ReturnValue"] ?? uint.MaxValue, CultureInfo.InvariantCulture);
    }
}
