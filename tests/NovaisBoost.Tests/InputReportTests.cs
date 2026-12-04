using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class InputReportTests
{
    private static UsbPollingResult Device(string name, UsbDeviceKind kind, double? hz) => new(name, kind, UsbSpeed.Full, hz);

    private static InputReport Report(IReadOnlyList<UsbPollingResult>? polling = null, IReadOnlyList<UsbDevice>? usb = null,
        MouseAccelerationState? acceleration = null, double? measured = null) => new(polling ?? [], usb ?? [], acceleration, measured);

    [Fact]
    public void AccelerationSpeedZeroIsOffAndAnyOtherValueIsOn()
    {
        Assert.False(new MouseAccelerationState(0, 0, 0).Enabled);
        Assert.True(new MouseAccelerationState(1, 6, 10).Enabled);
        Assert.Empty(InputAnalysis.Evaluate(Report(acceleration: new(0, 0, 0))));
        var finding = Assert.Single(InputAnalysis.Evaluate(Report(acceleration: new(1, 6, 10))));
        Assert.Equal("input-acceleration", finding.Id);
        Assert.Equal(Severity.Info, finding.Severity);
    }

    [Theory]
    [InlineData(125, true)]
    [InlineData(250, true)]
    [InlineData(500, false)]
    [InlineData(1000, false)]
    [InlineData(8000, false)]
    public void OnlyAMouseBelowFiveHundredHertzIsLowPolling(double hz, bool flagged)
    {
        var findings = InputAnalysis.Evaluate(Report([Device("Mouse", UsbDeviceKind.Mouse, hz), Device("Teclado", UsbDeviceKind.Keyboard, 125)]));
        Assert.Equal(flagged, findings.Any(finding => finding.Id == "input-low-polling"));
        Assert.DoesNotContain(findings, finding => finding.Title.Contains("Teclado", StringComparison.Ordinal));
    }

    [Fact]
    public void MeasuredRateFarBelowTheRequestedOneIsAWarning()
    {
        var polling = new[] { Device("Mouse", UsbDeviceKind.Mouse, 1000) };
        Assert.Equal("input-measured-below-requested", Assert.Single(InputAnalysis.Evaluate(Report(polling, measured: 400))).Id);
        Assert.Empty(InputAnalysis.Evaluate(Report(polling, measured: 700)));
        // Above 1000 Hz the window messages of the test lose events, so a lower measurement proves nothing.
        Assert.Empty(InputAnalysis.Evaluate(Report([Device("Mouse", UsbDeviceKind.Mouse, 8000)], measured: 1000)));
        Assert.Empty(InputAnalysis.Evaluate(Report([], measured: 100)));
    }

    [Fact]
    public void MouseOrKeyboardSharingAControllerWithACaptureCardIsReported()
    {
        UsbDevice[] devices =
        [
            new("Mouse", UsbDeviceKind.Mouse, "xHCI A"), new("Capturadora", UsbDeviceKind.Capture, "xHCI A"),
            new("Teclado", UsbDeviceKind.Keyboard, "xHCI B"), new("Headset", UsbDeviceKind.Audio, "xHCI B"),
            new("Câmera", UsbDeviceKind.Camera, "xHCI C")
        ];
        var finding = Assert.Single(InputAnalysis.Evaluate(Report(usb: devices)));
        Assert.Equal("input-shared-controller", finding.Id);
        Assert.Contains("Capturadora", finding.Title);
        Assert.Contains("xHCI A", finding.Detail);
    }
}
