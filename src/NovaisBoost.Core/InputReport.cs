namespace NovaisBoost.Core;

/// <summary>"Enhance pointer precision" (HKCU\Control Panel\Mouse): MouseSpeed 0 is off, 1 and 2 turn the acceleration curve on.</summary>
public sealed record MouseAccelerationState(int MouseSpeed, int Threshold1, int Threshold2)
{
    public bool Enabled => MouseSpeed != 0;
}

/// <summary>F37.6: everything that decides how fast and how steadily a keyboard and mouse reach the game.</summary>
/// <param name="Polling">bInterval read from the USB hub (F35.7), keyboard and mouse.</param>
/// <param name="Usb">Input and heavy devices by host controller (the same list the diagnosis uses).</param>
/// <param name="MeasuredMouseHz">Raw Input rate from the 5 s mouse test, when it was run in this session.</param>
public sealed record InputReport(IReadOnlyList<UsbPollingResult> Polling, IReadOnlyList<UsbDevice> Usb, MouseAccelerationState? Acceleration,
    double? MeasuredMouseHz = null);

public static class InputAnalysis
{
    /// <summary>A mouse that asks for fewer reports than this (125 or 250 Hz) adds up to 8 ms of delay per movement.</summary>
    public const double LowMouseHz = 500;

    /// <summary>The Raw Input test measures messages of the window, which lose events above 1000 Hz; below this share of the requested rate is a problem.</summary>
    public const double MeasuredShare = 0.6;

    public static IReadOnlyList<Finding> Evaluate(InputReport report)
    {
        var findings = new List<Finding>();
        if (report.Acceleration is { Enabled: true } acceleration)
            findings.Add(new Finding("input-acceleration", Severity.Info, Strings.T("input.accelTitle"),
                Strings.T("input.accelDetail", acceleration.MouseSpeed), Strings.T("input.accelAdvice"), @"HKCU\Control Panel\Mouse [MouseSpeed]"));
        foreach (var mouse in report.Polling.Where(device => device.Kind == UsbDeviceKind.Mouse && device.PollingHz is { } hz && hz < LowMouseHz))
            findings.Add(new Finding("input-low-polling", Severity.Info, Strings.T("input.pollingTitle", mouse.Name, mouse.PollingHz!.Value),
                Strings.T("input.pollingDetail", 1000 / mouse.PollingHz.Value), Strings.T("input.pollingAdvice"), "USB bInterval"));
        if (report.MeasuredMouseHz is { } measured && report.Polling.Where(device => device.Kind == UsbDeviceKind.Mouse && device.PollingHz is not null)
                .Select(device => device.PollingHz!.Value).DefaultIfEmpty(0).Max() is var requested and > 0 && requested <= 1000 && measured < requested * MeasuredShare)
            findings.Add(new Finding("input-measured-below-requested", Severity.Warning, Strings.T("input.measuredTitle", measured, requested),
                Strings.T("input.measuredDetail"), Strings.T("input.measuredAdvice"), "Raw Input + USB bInterval"));
        foreach (var group in report.Usb.GroupBy(device => device.Controller))
        {
            var heavy = group.Where(device => device.Kind is UsbDeviceKind.Camera or UsbDeviceKind.Capture).ToArray();
            if (group.Any(device => device.Kind is UsbDeviceKind.Mouse or UsbDeviceKind.Keyboard) && heavy.Length > 0)
                findings.Add(new Finding("input-shared-controller", Severity.Info, Strings.T("input.sharedTitle", string.Join(", ", heavy.Select(device => device.Name))),
                    Strings.T("input.sharedDetail", group.Key), Strings.T("input.sharedAdvice"), "Win32_PnPEntity + CM_Get_Parent"));
        }
        return findings;
    }
}
