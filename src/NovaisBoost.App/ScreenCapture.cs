using System.Text.RegularExpressions;
using System.IO;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>F39.3: runs a terminal view against an in-memory console, so the GUI can show the same screen as plain text.</summary>
internal static partial class ScreenCapture
{
    private static readonly Lock Gate = new();

    internal static string Render(Action draw, int width = 110)
    {
        lock (Gate)
        {
            using var writer = new StringWriter();
            var console = AnsiConsole.Create(new AnsiConsoleSettings
            {
                Ansi = AnsiSupport.No, ColorSystem = ColorSystemSupport.NoColors, Interactive = InteractionSupport.No,
                Out = new AnsiConsoleOutput(writer)
            });
            console.Profile.Width = width;
            var previous = AnsiConsole.Console;
            var previousInput = Console.In;
            AnsiConsole.Console = console;
            Console.SetIn(new StringReader(string.Empty));
            try
            {
                draw();
            }
            finally
            {
                AnsiConsole.Console = previous;
                Console.SetIn(previousInput);
            }
            // Some CI hosts make Spectre emit styling anyway; the window shows plain text, so drop any escape sequence.
            return Strip(writer.ToString()).TrimEnd();
        }
    }

    /// <summary>The read-only screens the window embeds, by <see cref="GuiScreen.Id"/>; null for screens that open in the terminal app.</summary>
    internal static string? Screen(string id, AppServices app) => id switch
    {
        "diagnostic" => Render(() => DiagnosticViewText(app)),
        "universal" => Render(() => new ConsoleUi(app).Preview(TweakLevel.Competitive)),
        "hardware" => Render(() => HardwareCard.Draw(app.HardwareSummary())),
        "games" => Render(() => new Views(app, new ConsoleUi(app)).Games()),
        "guardian" => Render(() => new Views(app, new ConsoleUi(app)).Guardian()),
        "schedules" => Render(() => new Views(app, new ConsoleUi(app)).Schedules()),
        "benchmark" => Render(() => new Views(app, new ConsoleUi(app)).Benchmark()),
        "backups" => Render(() => new ConsoleUi(app).ShowBackups()),
        "network" => Render(() => new Views(app, new ConsoleUi(app)).Network()),
        "repair" => Render(() => RepairView.Draw(RepairView.Scan(app), RepairView.FindRecentCrashSuggestion(app), showTerminalHint: true)),
        "settings" => Render(() => new SettingsView(app).Run()),
        "metrics" => Render(() => MetricsView.Draw(Core.Telemetry.MetricCatalog.LoadEmbedded())),
        "input" => Render(() => InputReportView.Draw(InputReportView.Build(app))),
        "explain" => Render(() => ExplainView.Run(null, false, app)),
        _ => null
    };

    internal static string Strip(string text) => EscapeSequence().Replace(text, "");

    [GeneratedRegex(@"\[[0-9;?]*[A-Za-z]")]
    private static partial Regex EscapeSequence();

    private static void DiagnosticViewText(AppServices app) => DiagnosticView.Run(app);
}
