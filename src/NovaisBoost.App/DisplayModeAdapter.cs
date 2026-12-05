using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Real display mode access used only by the explicitly confirmed display.refresh_max action.</summary>
internal sealed class WindowsDisplayModes(Func<TimeSpan, bool> confirm, IActionLog log) : IDisplayModeSettings
{
    private const int AttachedToDesktop = 0x1;
    private const int PrimaryDisplay = 0x4;
    private const int CurrentSettings = -1;
    private const int TestMode = 0x2;
    private const int DmPelsWidth = 0x00080000;
    private const int DmPelsHeight = 0x00100000;
    private const int DmDisplayFrequency = 0x00400000;

    public DisplayModeState ReadCurrent(DisplayRefreshMaxAction action)
    {
        var display = ActiveDisplay();
        var mode = NewMode();
        if (!EnumDisplaySettings(display.DeviceName!, CurrentSettings, ref mode) || mode.PelsWidth <= 0 || mode.PelsHeight <= 0 || mode.DisplayFrequency <= 1)
            throw new InvalidOperationException(Strings.T("display.refresh_max.noMode"));
        return new DisplayModeState(display.DeviceName!, mode.PelsWidth, mode.PelsHeight, mode.DisplayFrequency);
    }

    public DisplayModeState ReadMaximum(DisplayRefreshMaxAction action)
    {
        var current = ReadCurrent(action);
        var maximum = current.RefreshRate;
        for (var index = 0; ; index++)
        {
            var candidate = NewMode();
            if (!EnumDisplaySettings(current.DeviceName, index, ref candidate))
                break;
            if (candidate.PelsWidth == current.Width && candidate.PelsHeight == current.Height && candidate.DisplayFrequency > maximum)
                maximum = candidate.DisplayFrequency;
        }
        return current with { RefreshRate = maximum };
    }

    public bool ApplyWithRollback(DisplayModeState previous, DisplayModeState target, TimeSpan confirmationWindow)
    {
        ArgumentOutOfRangeException.ThrowIfLessThanOrEqual(confirmationWindow, TimeSpan.Zero);
        Write(target);
        var state = 0;
        using var rollback = new Timer(_ =>
        {
            if (Interlocked.CompareExchange(ref state, 2, 0) != 0)
                return;
            try
            {
                Write(previous);
                log.Warning(Strings.T("display.refresh_max.autoRollback"));
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Error($"Falha no rollback automático da taxa do monitor: {error.Message}");
            }
        }, null, confirmationWindow, Timeout.InfiniteTimeSpan);

        try
        {
            if (confirm(confirmationWindow) && Interlocked.CompareExchange(ref state, 1, 0) == 0)
            {
                log.Info(Strings.T("display.refresh_max.confirmed"));
                return true;
            }
        }
        catch
        {
            RestorePending(previous, ref state);
            throw;
        }

        RestorePending(previous, ref state);
        return false;
    }

    public void Write(DisplayModeState mode)
    {
        if (string.IsNullOrWhiteSpace(mode.DeviceName) || mode.Width <= 0 || mode.Height <= 0 || mode.RefreshRate <= 1)
            throw new InvalidDataException(Strings.T("display.refresh_max.invalidMode"));
        var testMode = NativeMode(mode);
        if (ChangeDisplaySettingsEx(mode.DeviceName, ref testMode, IntPtr.Zero, TestMode, IntPtr.Zero) != 0)
            throw new InvalidOperationException(Strings.T("display.refresh_max.applyFailed", mode.Width, mode.Height, mode.RefreshRate));
        var applyMode = NativeMode(mode);
        if (ChangeDisplaySettingsEx(mode.DeviceName, ref applyMode, IntPtr.Zero, 0, IntPtr.Zero) != 0)
            throw new InvalidOperationException(Strings.T("display.refresh_max.applyFailed", mode.Width, mode.Height, mode.RefreshRate));
    }

    private static DisplayDevice ActiveDisplay()
    {
        DisplayDevice? first = null;
        for (uint index = 0; ; index++)
        {
            var display = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevices(null, index, ref display, 0))
                break;
            if ((display.StateFlags & AttachedToDesktop) == 0 || string.IsNullOrWhiteSpace(display.DeviceName))
                continue;
            first ??= display;
            if ((display.StateFlags & PrimaryDisplay) != 0)
                return display;
        }
        return first ?? throw new InvalidOperationException(Strings.T("display.refresh_max.noDisplay"));
    }

    private static DevMode NewMode() => new()
    {
        DeviceName = string.Empty,
        FormName = string.Empty,
        Size = (short)Marshal.SizeOf<DevMode>()
    };

    private static DevMode NativeMode(DisplayModeState mode) => new()
    {
        DeviceName = string.Empty,
        FormName = string.Empty,
        Size = (short)Marshal.SizeOf<DevMode>(),
        Fields = DmPelsWidth | DmPelsHeight | DmDisplayFrequency,
        PelsWidth = mode.Width,
        PelsHeight = mode.Height,
        DisplayFrequency = mode.RefreshRate
    };

    private void RestorePending(DisplayModeState previous, ref int state)
    {
        if (Interlocked.CompareExchange(ref state, 2, 0) != 0)
            return;
        Write(previous);
        log.Warning(Strings.T("display.refresh_max.manualRollback"));
    }

    [DllImport("user32.dll", EntryPoint = "EnumDisplayDevicesW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool EnumDisplayDevices(string? device, uint index, ref DisplayDevice info, uint flags);

    [DllImport("user32.dll", EntryPoint = "EnumDisplaySettingsW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern bool EnumDisplaySettings(string device, int mode, ref DevMode info);

    [DllImport("user32.dll", EntryPoint = "ChangeDisplaySettingsExW", CharSet = CharSet.Unicode, ExactSpelling = true)]
    [DefaultDllImportSearchPaths(DllImportSearchPath.System32)]
    private static extern int ChangeDisplaySettingsEx(string device, ref DevMode mode, IntPtr window, int flags, IntPtr parameter);

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string? DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string? DeviceString;
        public int StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string? DeviceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string? DeviceKey;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string? DeviceName;
        public short SpecVersion, DriverVersion, Size, DriverExtra;
        public int Fields, PositionX, PositionY, DisplayOrientation, DisplayFixedOutput;
        public short Color, Duplex, YResolution, TtOption, Collate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string? FormName;
        public short LogPixels;
        public int BitsPerPel, PelsWidth, PelsHeight, DisplayFlags, DisplayFrequency;
        public int IcmMethod, IcmIntent, MediaType, DitherType, Reserved1, Reserved2, PanningWidth, PanningHeight;
    }
}

internal static class DisplayModeConfirmation
{
    public static bool Confirm(TimeSpan timeout)
    {
        Console.WriteLine(Strings.T("display.refresh_max.confirmPrompt", Math.Ceiling(timeout.TotalSeconds)));
        if (Console.IsInputRedirected || Console.IsOutputRedirected)
            return Wait(timeout);

        var deadline = DateTime.UtcNow + timeout;
        while (DateTime.UtcNow < deadline)
        {
            try
            {
                if (Console.KeyAvailable)
                    return Console.ReadKey(intercept: true).Key == ConsoleKey.Enter;
            }
            catch (InvalidOperationException)
            {
                return Wait(deadline - DateTime.UtcNow);
            }
            Thread.Sleep(50);
        }
        return false;
    }

    private static bool Wait(TimeSpan duration)
    {
        if (duration > TimeSpan.Zero)
            Thread.Sleep(duration);
        return false;
    }
}
