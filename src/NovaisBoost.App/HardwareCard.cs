using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal sealed record HardwareCardData(string? Windows, string? Cpu, string? Gpu, long? MemoryBytes,
    FormFactor FormFactor, string? FormFactorSource, bool OverrideIgnored)
{
    public static HardwareCardData FromSnapshot(HardwareSnapshot pc) => new($"{pc.Os.Caption} · build {pc.Os.Build}", pc.Cpu?.Name,
        pc.Gpus.Count == 0 ? null : string.Join(" / ", pc.Gpus.Select(device => device.Name)), pc.Memory?.TotalBytes,
        pc.Os.FormFactor, pc.Os.FormFactorSource, pc.Os.FormFactorOverrideIgnored);
}

internal static class HardwareCard
{
    public static HardwareCardData Read(IActionLog log, FormFactorPreference preference)
    {
        var windows = ReadWmi("Windows", () => JoinNames(Wmi.Query("SELECT Caption, BuildNumber FROM Win32_OperatingSystem",
            item => $"{item["Caption"]} · build {item["BuildNumber"]}")), log);
        var cpu = ReadWmi("CPU", () => JoinNames(Wmi.Query("SELECT Name FROM Win32_Processor", item => item["Name"] as string)), log);
        var gpu = ReadWmi("GPU", () => JoinNames(Wmi.Query("SELECT Name FROM Win32_VideoController", item => item["Name"] as string)), log);
        var ram = ReadWmi("RAM", () => Wmi.Query("SELECT TotalPhysicalMemory FROM Win32_ComputerSystem",
            item => item["TotalPhysicalMemory"] is ulong bytes && bytes <= long.MaxValue ? (long?)bytes : null).FirstOrDefault(), log);
        var form = FormFactorProbe.Detect(preference, log);
        return new(windows, cpu, gpu, ram, form.Value, form.Source, form.DesktopOverrideIgnored);
    }

    public static void Draw(HardwareCardData card)
    {
        var unavailable = Strings.T("hardwareCard.unavailable");
        var ram = card.MemoryBytes is > 0
            ? $"{(card.MemoryBytes.Value / 1_073_741_824d).ToString("0.#", CultureInfo.GetCultureInfo(Strings.Language))} GiB"
            : unavailable;

        var grid = new Grid().AddColumn().AddColumn();
        grid.AddRow("[grey]Windows[/]", Markup.Escape(card.Windows ?? unavailable));
        grid.AddRow(Markup.Escape(Strings.T("formFactor.label")), Markup.Escape(FormatFormFactor(card.FormFactor, card.FormFactorSource)));
        grid.AddRow("[grey]CPU[/]", Markup.Escape(card.Cpu ?? unavailable));
        grid.AddRow("[grey]GPU[/]", Markup.Escape(card.Gpu ?? unavailable));
        grid.AddRow("[grey]RAM[/]", Markup.Escape(ram));
        AnsiConsole.Write(new Panel(grid).Header(Strings.T("hardwareCard.title")).Border(BoxBorder.Rounded));
        if (card.OverrideIgnored)
            DrawOverrideWarning();
        AnsiConsole.WriteLine();
    }

    internal static string FormatFormFactor(FormFactor factor, string? source)
    {
        var label = Strings.T(factor switch
        {
            FormFactor.Desktop => "formFactor.desktop",
            FormFactor.Laptop => "formFactor.laptop",
            _ => "formFactor.unknown"
        });
        return factor == FormFactor.Unknown || string.IsNullOrEmpty(source) ? label : $"{label} · {source}";
    }

    internal static void DrawOverrideWarning() => AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("formFactor.overrideIgnored"))}[/]");

    private static string? JoinNames(IEnumerable<string?> values)
    {
        var names = values.Where(value => !string.IsNullOrWhiteSpace(value)).Select(value => value!.Trim()).Distinct().ToArray();
        return names.Length == 0 ? null : string.Join(" / ", names);
    }

    private static T? ReadWmi<T>(string label, Func<T?> read, IActionLog log)
    {
        try
        {
            var value = read();
            if (value is null)
                log.Warning($"Sem dados WMI para {label}.");
            return value;
        }
        catch (Exception error) when (error is ManagementException or COMException or UnauthorizedAccessException)
        {
            log.Warning($"Consulta WMI de {label} falhou: {error.Message}");
            return default;
        }
    }
}
