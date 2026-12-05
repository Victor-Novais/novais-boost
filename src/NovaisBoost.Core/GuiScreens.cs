namespace NovaisBoost.Core;

/// <summary>How a terminal screen is available in the graphical app.</summary>
public enum GuiAccess
{
    /// <summary>Shown inside the window (the same view the terminal draws, as text).</summary>
    Embedded,
    /// <summary>Needs a running session or typed answers (benchmark, Guardian...): the window opens it in the terminal app, one click away.</summary>
    Terminal
}

/// <param name="MenuKey">i18n key of the terminal menu entry this screen mirrors.</param>
public sealed record GuiScreen(string Id, string MenuKey, GuiAccess Access);

/// <summary>F39.3: every entry of the terminal menu has a place in the GUI, either embedded or one click away in the terminal app.</summary>
public static class GuiScreens
{
    public static IReadOnlyList<GuiScreen> All { get; } =
    [
        new("diagnostic", "menu.diagnostic", GuiAccess.Embedded),
        new("universal", "menu.universal", GuiAccess.Embedded),
        new("hardware", "menu.hardware", GuiAccess.Embedded),
        new("games", "menu.games", GuiAccess.Embedded),
        new("guardian", "menu.guardian", GuiAccess.Embedded),
        new("schedules", "menu.schedules", GuiAccess.Embedded),
        new("benchmark", "menu.benchmark", GuiAccess.Embedded),
        new("backups", "menu.backups", GuiAccess.Embedded),
        new("network", "menu.network", GuiAccess.Embedded),
        new("repair", "menu.repair", GuiAccess.Embedded),
        new("settings", "menu.settings", GuiAccess.Embedded),
        // Read-only reports with no menu entry in the terminal (command line only) that the window also shows.
        new("metrics", "gui.screen.metrics", GuiAccess.Embedded),
        new("input", "gui.screen.input", GuiAccess.Embedded),
        new("explain", "gui.screen.explain", GuiAccess.Embedded)
    ];
}
