using System.Globalization;
using Microsoft.Win32;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal interface IInputSettings
{
    MouseAccelerationState? ReadMouse();
}

/// <summary>Reads "Enhance pointer precision" from the current user's registry. Read-only.</summary>
internal sealed class WindowsInputSettings : IInputSettings
{
    public static readonly WindowsInputSettings Instance = new();
    private WindowsInputSettings() { }

    public MouseAccelerationState? ReadMouse()
    {
        using var key = Registry.CurrentUser.OpenSubKey(@"Control Panel\Mouse");
        return key is null ? null : new MouseAccelerationState(Number(key, "MouseSpeed"), Number(key, "MouseThreshold1"), Number(key, "MouseThreshold2"));
    }

    private static int Number(RegistryKey key, string name) =>
        int.TryParse(key.GetValue(name)?.ToString(), NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) ? value : 0;
}

/// <summary>F37.6: "--entrada": polling of keyboard and mouse, shared USB controllers and mouse acceleration, in one report.</summary>
internal static class InputReportView
{
    internal static InputReport Build(AppServices app, IUsbTopology? topology = null, IInputSettings? settings = null) =>
        new(UsbPollingProbe.Read(topology ?? app.UsbTopology), app.Pc.Deep?.Usb ?? [], (settings ?? app.InputSettings).ReadMouse());

    internal static object Json(InputReport report) => new { report.Polling, report.Usb, report.Acceleration, findings = InputAnalysis.Evaluate(report) };

    internal static void Draw(InputReport report)
    {
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        AnsiConsole.Write(new Rule($"[bold]{Markup.Escape(Strings.T("input.title"))}[/]").RuleStyle("purple").LeftJustified());
        var table = new Table().Border(TableBorder.Rounded).BorderColor(Color.Purple).AddColumn(Strings.T("input.device")).AddColumn(Strings.T("input.speed"))
            .AddColumn(new TableColumn(Strings.T("input.interval")).RightAligned());
        foreach (var device in report.Polling)
            table.AddRow(Markup.Escape(device.Name), device.Speed.ToString(), device.PollingHz is { } hz ? hz.ToString("N0", culture) + " Hz" : "—");
        if (report.Polling.Count > 0)
            AnsiConsole.Write(table);
        else
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(Strings.T("input.noUsb"))}[/]");
        AnsiConsole.MarkupLine(report.Acceleration is { } mouse
            ? Markup.Escape(Strings.T(mouse.Enabled ? "input.accelOn" : "input.accelOff")) : $"[grey]{Markup.Escape(Strings.T("input.accelUnknown"))}[/]");
        foreach (var group in report.Usb.GroupBy(device => device.Controller))
            AnsiConsole.MarkupLine($"[grey]{Markup.Escape(group.Key)}:[/] {Markup.Escape(string.Join(", ", group.Select(device => $"{device.Name} ({device.Kind})")))}");
        var findings = InputAnalysis.Evaluate(report);
        if (findings.Count == 0)
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("input.healthy"))}[/]");
        foreach (var finding in findings)
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(finding.Title)}[/] — {Markup.Escape(finding.Detail)} {Markup.Escape(finding.Recommendation)}");
    }
}
