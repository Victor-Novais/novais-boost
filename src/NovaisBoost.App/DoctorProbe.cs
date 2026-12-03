using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class DoctorProbe
{
    internal static DoctorInput Capture(bool isAdmin)
    {
        var queries = new List<DoctorWmi>();
        T[] Query<T>(string name, Func<T[]> read, bool allowEmpty = false)
        {
            var (check, values) = Measure(name, read, allowEmpty);
            queries.Add(check);
            return values;
        }

        var os = Query("Win32_OperatingSystem", () => Wmi.Query("SELECT Caption FROM Win32_OperatingSystem", item => (string?)item["Caption"]));
        var computers = Query("Win32_ComputerSystem", () => Wmi.Query("SELECT PartOfDomain FROM Win32_ComputerSystem", item => item["PartOfDomain"] as bool?));
        var gpus = Query("Win32_VideoController", () => Wmi.Query("SELECT Name FROM Win32_VideoController", item => item["Name"] as string ?? ""));
        Query("Win32_PhysicalMemory", () => Wmi.Query(WindowsHardwareProbe.MemoryQuery, item => item["Capacity"], timeout: TimeSpan.FromSeconds(8)));
        var perfTimeout = TimeSpan.FromSeconds(5);
        Query(Doctor.PerfMemoryClass, () => Wmi.Within(() => Wmi.Query("SELECT AvailableMBytes, PoolNonpagedBytes FROM " + Doctor.PerfMemoryClass,
            item => (item["AvailableMBytes"], item["PoolNonpagedBytes"]), timeout: perfTimeout), perfTimeout));
        var antivirus = Query("AntivirusProduct", () => Wmi.Query("SELECT displayName FROM AntivirusProduct", item => item["displayName"] as string ?? "",
            @"root\SecurityCenter2"), allowEmpty: true);

        using var windowsKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var windows = new DoctorWindows(os.FirstOrDefault() ?? Environment.OSVersion.Version.ToString(), windowsKey?.GetValue("DisplayVersion") as string,
            windowsKey?.GetValue("EditionID") as string, Environment.OSVersion.Version.Build, windowsKey?.GetValue("UBR") as int?);
        var presentMon = Path.Combine(AppContext.BaseDirectory, "tools", PresentMonTool.FileName);
        var exists = File.Exists(presentMon);
        var hash = exists ? Try(() =>
        {
            using var stream = File.OpenRead(presentMon);
            return Convert.ToHexStringLower(SHA256.HashData(stream));
        }, (string?)null) : null;
        var drives = new[] { Environment.SystemDirectory, AppContext.BaseDirectory }
            .Select(path => Path.GetPathRoot(path)!).Distinct(StringComparer.OrdinalIgnoreCase)
            .Select(root => new DoctorDisk(root.TrimEnd('\\'), Try<long?>(() => new DriveInfo(root).AvailableFreeSpace, null))).ToArray();
        var vendors = gpus.Where(name => !string.IsNullOrWhiteSpace(name)).Select(GpuClassifier.Vendor).ToArray();
        var memoryTimer = Stopwatch.StartNew();
        var lists = Try<MemoryStats?>(() => NativeMemory.ReadLists(), null);
        memoryTimer.Stop();
        return new DoctorInput(windows, RuntimeInformation.OSArchitecture.ToString(), isAdmin, queries,
            vendors.Length == 0 ? null : vendors.Contains(GpuVendor.Nvidia), vendors.Length == 0 ? null : vendors.Contains(GpuVendor.Amd),
            Try<bool?>(() => NvidiaDrs.IsAvailable, null), Try<bool?>(() => Nvml.IsAvailable(), null), Try<bool?>(() => AmdAdlx.DriverHasAdlx, null),
            hash, exists, drives, queries[^1].Responded ? ThirdPartyAntivirus(antivirus) : null, computers.FirstOrDefault(),
            Try<bool?>(() => IsDeviceRegisteredWithManagement(out var managed, 0, IntPtr.Zero) == 0 ? managed : null, null),
            Try(() => WindowsHardwareProbe.ReadOptimizers(), (IReadOnlyList<string>?)null), lists, memoryTimer.ElapsedMilliseconds);
    }

    internal static (DoctorWmi Check, T[] Results) Measure<T>(string name, Func<T[]> read, bool allowEmpty)
    {
        var timer = Stopwatch.StartNew();
        try
        {
            var rows = read();
            var ok = allowEmpty || rows.Length > 0;
            return (new DoctorWmi(name, timer.ElapsedMilliseconds, ok, ok ? null : Strings.T("doctor.noRows")), rows);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            return (new DoctorWmi(name, timer.ElapsedMilliseconds, false, error.Message), []);
        }
    }

    internal static string[] ThirdPartyAntivirus(IEnumerable<string> names) => names.Select(name => name.Trim())
        .Where(name => name.Length > 0 && !name.Contains("Windows Defender", StringComparison.OrdinalIgnoreCase) &&
            !name.Contains("Microsoft Defender", StringComparison.OrdinalIgnoreCase))
        .Distinct(StringComparer.OrdinalIgnoreCase).Order(StringComparer.OrdinalIgnoreCase).ToArray();

    private static T Try<T>(Func<T> read, T fallback)
    {
        try { return read(); }
        catch (Exception error) when (error is not OutOfMemoryException) { return fallback; }
    }

    [DllImport("mdmregistration.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern int IsDeviceRegisteredWithManagement([MarshalAs(UnmanagedType.Bool)] out bool registered, uint upnLength, IntPtr upn);
}

internal static class DoctorView
{
    internal static void Draw(DoctorReport report)
    {
        var table = new Table().Border(TableBorder.Rounded).Title(Strings.T("doctor.title"))
            .AddColumn(Strings.T("doctor.status")).AddColumn(Strings.T("doctor.check")).AddColumn(Strings.T("doctor.result"));
        foreach (var check in report.Checks)
        {
            var (color, label) = check.Status switch
            {
                DoctorStatus.Green => ("green", "doctor.green"),
                DoctorStatus.Yellow => ("yellow", "doctor.yellow"),
                _ => ("red", "doctor.red")
            };
            var name = check.Id.StartsWith("wmi.", StringComparison.Ordinal) ? check.Id[4..] :
                check.Id.StartsWith("disk.", StringComparison.Ordinal) ? Strings.T("doctor.disk", check.Id[5..]) : Strings.T("doctor." + check.Id);
            table.AddRow($"[bold {color}]{Markup.Escape(Strings.T(label))}[/]", Markup.Escape(name), Markup.Escape(check.Detail));
        }
        AnsiConsole.Write(table);
    }
}
