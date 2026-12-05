using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record GuiActionAvailability(bool CanApply, bool CanRevert, string? RestrictionReason);

/// <summary>Write actions in the GUI follow the same Windows support gate as the terminal.</summary>
internal static class GuiActionPolicy
{
    public static GuiActionAvailability ForWindowsBuild(int windowsBuild)
    {
        var canWrite = WindowsSupport.Level(windowsBuild) == WindowsSupportLevel.Full;
        return new(canWrite, canWrite, canWrite ? null : WindowsSupport.Notice(windowsBuild));
    }
}
