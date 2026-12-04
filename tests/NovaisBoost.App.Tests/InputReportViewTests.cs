using NovaisBoost.App;
using NovaisBoost.Core;
using Spectre.Console;
using Spectre.Console.Testing;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class InputReportViewTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public InputReportViewTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    private sealed class Settings(MouseAccelerationState? state) : IInputSettings
    {
        public MouseAccelerationState? ReadMouse() => state;
    }

    private sealed class Topology : IUsbTopology
    {
        public IReadOnlyList<UsbInputDevice> InputDevices() => [new("Mouse HID", UsbDeviceKind.Mouse, @"\\?\hub#1", 1)];

        public byte[]? Connection(string hubPath, int port)
        {
            var buffer = new byte[UsbPolling.HeaderSize + UsbPolling.PipeSize];
            buffer[23] = (byte)UsbSpeed.Full;
            BitConverter.TryWriteBytes(buffer.AsSpan(27), 1u);
            BitConverter.TryWriteBytes(buffer.AsSpan(31), 1u);
            buffer[UsbPolling.HeaderSize + 2] = 0x81;
            buffer[UsbPolling.HeaderSize + 3] = 0x03;
            buffer[UsbPolling.HeaderSize + 6] = 8;
            return buffer;
        }
    }

    private sealed class EmptyTopology : IUsbTopology
    {
        public IReadOnlyList<UsbInputDevice> InputDevices() => [];
        public byte[]? Connection(string hubPath, int port) => null;
    }

    private static string Draw(InputReport report)
    {
        using var terminal = new TestConsole().Width(180);
        var previous = AnsiConsole.Console;
        AnsiConsole.Console = terminal;
        try
        {
            InputReportView.Draw(report);
            return terminal.Output;
        }
        finally { AnsiConsole.Console = previous; }
    }

    [Fact]
    public void ReportJoinsPollingUsbLayoutAndAccelerationAndExplainsEachProblem()
    {
        using var fixture = new MenuFixture();
        fixture.Hardware = fixture.Hardware with
        {
            Deep = new DeepInfo(Usb: [new("Mouse HID", UsbDeviceKind.Mouse, "xHCI A"), new("Capturadora", UsbDeviceKind.Capture, "xHCI A")])
        };
        var app = fixture.Create([]);
        var report = InputReportView.Build(app, new Topology(), new Settings(new MouseAccelerationState(1, 6, 10)));
        Assert.Equal(125, Assert.Single(report.Polling).PollingHz);
        Assert.Equal(2, report.Usb.Count);
        Assert.True(report.Acceleration!.Enabled);

        var screen = Draw(report);
        Assert.Contains("Mouse HID", screen);
        Assert.Contains("LIGADO", screen);
        Assert.Contains("xHCI A", screen);
        Assert.Contains(Strings.T("input.accelTitle"), screen);
        Assert.Contains(Strings.T("input.pollingTitle", report.Polling[0].Name, 125d), screen);
        Assert.Contains("Capturadora", screen);
        Assert.Equal(3, InputAnalysis.Evaluate(report).Count);
    }

    [Fact]
    public void HealthyInputAndMissingReadersAreExplainedInsteadOfShownAsZero()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([]);
        var report = InputReportView.Build(app, new EmptyTopology(), new Settings(null));
        var screen = Draw(report);
        Assert.Contains(Strings.T("input.noUsb"), screen);
        Assert.Contains(Strings.T("input.accelUnknown"), screen);
        Assert.Contains(Strings.T("input.healthy"), screen);
        Assert.Null(report.Acceleration);
    }
}
