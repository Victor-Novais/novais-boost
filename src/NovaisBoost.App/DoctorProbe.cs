using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using Microsoft.Win32;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record DoctorWmiValue(string? Value, GpuPciId? PciId = null);

internal static class DoctorProbe
{
    internal static (DoctorWmi Check, DoctorWmiValue[] Results)[] CollectWmi(
        Func<string, string, Func<System.Management.ManagementBaseObject, DoctorWmiValue>, string, bool, (DoctorWmi, DoctorWmiValue[])> read)
    {
        (DoctorWmi, DoctorWmiValue[]) Query(string name, string field, string scope = @"root\cimv2", bool allowEmpty = false) =>
            read(name, $"SELECT {field} FROM {name}", item => new(Convert.ToString(item[field], CultureInfo.InvariantCulture)), scope, allowEmpty);
        return
        [
            Query("Win32_OperatingSystem", "Caption"),
            Query("Win32_ComputerSystem", "PartOfDomain"),
            read("Win32_VideoController", "SELECT Name, PNPDeviceID FROM Win32_VideoController", item =>
                new(item["Name"] as string, GpuPciId.FromWindowsId(item["PNPDeviceID"] as string)), @"root\cimv2", false),
            Query("Win32_PhysicalMemory", "Capacity"),
            Query("Win32_Processor", "Name"),
            Query("AntivirusProduct", "displayName", @"root\SecurityCenter2", allowEmpty: true)
        ];
    }

    internal static DoctorInput Capture(bool isAdmin, AppServices app)
    {
        var timeout = TimeSpan.FromMilliseconds(500);
        var reads = CollectWmi((name, query, select, scope, allowEmpty) =>
            Measure(name, () => Wmi.Within(() => Wmi.Query(query, select, scope, timeout), timeout), allowEmpty));
        var queries = reads.Select(read => read.Check).ToArray();
        var os = reads[0].Results.FirstOrDefault()?.Value;
        var domain = bool.TryParse(reads[1].Results.FirstOrDefault()?.Value, out var joined) ? joined : (bool?)null;
        var gpus = reads[2].Results.Where(item => !string.IsNullOrWhiteSpace(item.Value))
            .Select(item => new DoctorGpu(item.Value!.Trim(), item.PciId)).ToArray();
        var cpus = reads[4].Results.Select(item => item.Value).OfType<string>()
            .Where(name => !string.IsNullOrWhiteSpace(name)).Select(name => name.Trim()).Distinct(StringComparer.Ordinal).ToArray();
        var antivirus = reads[^1].Results.Select(item => item.Value).OfType<string>();

        using var windowsKey = Registry.LocalMachine.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion");
        var windows = new DoctorWindows(os ?? Environment.OSVersion.Version.ToString(), windowsKey?.GetValue("DisplayVersion") as string,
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
        var vendors = gpus.Select(gpu => gpu.PciId?.Vendor() ?? GpuClassifier.Vendor(gpu.Name)).ToArray();
        var memoryTimer = Stopwatch.StartNew();
        var lists = Try<MemoryStats?>(() => NativeMemory.ReadLists(), null);
        memoryTimer.Stop();
        var traces = WindowsHardwareProbe.CollectOptimizerTraces(app.Log, () => RepairView.Scan(app, TimeSpan.FromMilliseconds(900)));
        return new DoctorInput(windows, RuntimeInformation.OSArchitecture.ToString(), isAdmin, queries,
            vendors.Length == 0 ? null : vendors.Contains(GpuVendor.Nvidia), vendors.Length == 0 ? null : vendors.Contains(GpuVendor.Amd),
            Try<bool?>(() => NvidiaDrs.IsAvailable, null), Try<bool?>(() => Nvml.IsAvailable(), null), Try<bool?>(() => AmdAdlx.DriverHasAdlx, null),
            hash, exists, drives, queries[^1].Responded ? ThirdPartyAntivirus(antivirus) : null, domain,
            Try<bool?>(() => IsDeviceRegisteredWithManagement(out var managed, 0, IntPtr.Zero) == 0 ? managed : null, null),
            WindowsHardwareProbe.OptimizerNames(traces), lists, memoryTimer.ElapsedMilliseconds, traces,
            queries[4].Responded ? cpus : null, queries[2].Responded ? gpus : null);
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
