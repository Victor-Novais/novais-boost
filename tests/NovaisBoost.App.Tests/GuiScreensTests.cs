using NovaisBoost.App;
using NovaisBoost.Core;
using NovaisBoost.Gui;
using Avalonia.Automation;

namespace NovaisBoost.App.Tests;

[Collection("Console")]
public sealed class GuiScreensTests : IDisposable
{
    private readonly string _language = Strings.Language;

    public GuiScreensTests() => Strings.Use(Strings.Portuguese);

    public void Dispose() => Strings.Use(_language);

    [Fact]
    public void EveryTerminalMenuEntryHasAScreenInTheWindow()
    {
        var covered = GuiScreens.All.Select(screen => screen.MenuKey).ToHashSet(StringComparer.Ordinal);
        Assert.True(GuiScreens.All.Count >= 13);
        Assert.All(ConsoleUi.MenuKeys, key => Assert.Contains(key, covered));
        Assert.All(GuiScreens.All, screen => Assert.Equal(GuiAccess.Embedded, screen.Access));
        Assert.Equal(GuiScreens.All.Count, GuiScreens.All.Select(screen => screen.Id).Distinct(StringComparer.Ordinal).Count());
        foreach (var language in Strings.Languages)
            Assert.All(GuiScreens.All, screen => Assert.NotEqual(screen.MenuKey, Strings.In(language, screen.MenuKey)));
    }

    [Fact]
    public void EveryScreenRendersInsideTheWindowWithoutReadingUserInput()
    {
        using var fixture = new MenuFixture();
        var app = fixture.Create([MenuFixture.Tweak("first", "A [Primeiro]")], configure: runtime => runtime with
        {
            UsbTopology = new EmptyInputTopology(),
            InputSettings = new EmptyInputSettings()
        });
        foreach (var screen in GuiScreens.All)
        {
            var text = ScreenCapture.Screen(screen.Id, app);
            Assert.Equal(GuiAccess.Embedded, screen.Access);
            Assert.False(string.IsNullOrWhiteSpace(text), screen.Id);
            Assert.DoesNotContain('\u001b', text);
        }
        Assert.Contains("first", ScreenCapture.Screen("repair", app) + ScreenCapture.Screen("universal", app), StringComparison.Ordinal);
    }

    [Fact]
    public void CaptureStripsAnyEscapeSequenceTheHostEmitsAnyway()
    {
        Assert.Equal("negrito normal", ScreenCapture.Strip("[1mnegrito[0m [38;2;1;2;3mnormal"));
    }

    [Fact]
    public void GuiProblemCardShowsImpactActionAndGainStatusFromTheSharedReport()
    {
        var diagnostic = new DiagnosticReport(80,
            [new Finding("ram-single-channel", Severity.Warning, "RAM em canal único", "Um canal ativo.", "Ative dual-channel.")]);
        var item = Assert.Single(ProblemsFound.Build(diagnostic).Items);

        var text = MainWindow.FormatProblem(item);

        Assert.Contains(item.Detail, text);
        Assert.Contains(item.EstimatedImpactText, text);
        Assert.Contains(item.Action, text);
        LocalizedAssert.Contains("Ação sugerida", "Suggested action", text);
        LocalizedAssert.Contains("Ganho não medido neste PC", "Gain not measured on this PC", text);
    }

    [Fact]
    public void ReportResultButtonHasAnAccessibleNameAndOpensTheSavedHtml()
    {
        string? openedPath = null;
        var button = MainWindow.CreateOpenReportButton("fixture-report.html", path => openedPath = path);

        Assert.Equal(Strings.T("gui.openReport"), button.Content);
        Assert.Equal(Strings.T("gui.openReport"), AutomationProperties.GetName(button));
        Assert.True(button.Command!.CanExecute(null));
        button.Command.Execute(null);
        Assert.Equal("fixture-report.html", openedPath);
    }

    [Theory]
    [InlineData("Meu PC", true)]
    [InlineData("Máquina 2", true)]
    [InlineData("AB", false)]
    [InlineData("PC_name", false)]
    public void GuiUsesTheSharedPcNameValidation(string value, bool expected) => Assert.Equal(expected, MainWindow.IsValidPcName(value));

    [Fact]
    public void CaptureRestoresTheConsoleEvenWhenTheViewThrows()
    {
        var before = Spectre.Console.AnsiConsole.Console;
        Assert.Throws<InvalidOperationException>(() => ScreenCapture.Render(() => throw new InvalidOperationException()));
        Assert.Same(before, Spectre.Console.AnsiConsole.Console);
    }

    private sealed class EmptyInputTopology : IUsbTopology
    {
        public IReadOnlyList<UsbInputDevice> InputDevices() => [];
        public byte[]? Connection(string hubPath, int port) => null;
    }

    private sealed class EmptyInputSettings : IInputSettings
    {
        public MouseAccelerationState? ReadMouse() => null;
    }
}
