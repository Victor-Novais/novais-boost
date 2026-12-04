using System.Runtime.InteropServices;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class FormFactorProbe
{
    public static PowerSource ReadPowerSource()
    {
        var available = GetSystemPowerStatus(out var status);
        return MapPowerSource(available, status.ACLineStatus);
    }

    internal static PowerSource MapPowerSource(bool available, byte acLineStatus)
    {
        if (!available)
            return PowerSource.Unknown;
        return acLineStatus switch { 0 => PowerSource.Battery, 1 => PowerSource.Ac, _ => PowerSource.Unknown };
    }

    public static FormFactorDecision Detect(FormFactorPreference preference, IActionLog log)
    {
        const uint platformRoleV2 = 2; // winnt.h: POWER_PLATFORM_ROLE_V2
        var role = MapPlatformRole(PowerDeterminePlatformRoleEx(platformRoleV2));
        const int systemPowerCapabilities = 4;
        var available = CallNtPowerInformation(systemPowerCapabilities, IntPtr.Zero, 0, out var power, (uint)Marshal.SizeOf<PowerCapabilities>()) == 0;
        var timeout = TimeSpan.FromSeconds(2);
        var chassis = ReadChassis(() => Wmi.Within(() => Wmi.Query("SELECT ChassisTypes FROM Win32_SystemEnclosure",
            item => item["ChassisTypes"] as ushort[] ?? [], timeout: timeout).SelectMany(types => types).ToArray(), timeout), log);
        var decision = Classify(role, available, power.LidPresent, power.SystemBatteriesPresent, power.BatteriesAreShortTerm, chassis, preference);
        if (decision.DesktopOverrideIgnored)
            log.Warning(Strings.T("formFactor.overrideIgnored"));
        return decision;
    }

    internal static PlatformRole MapPlatformRole(int nativeRole) => nativeRole switch
    {
        1 => PlatformRole.Desktop,
        2 => PlatformRole.Mobile,
        3 => PlatformRole.Workstation,
        8 => PlatformRole.Slate,
        _ => PlatformRole.Unknown
    };

    internal static FormFactorDecision Classify(PlatformRole role, bool capabilitiesAvailable, byte lidPresent,
        byte batteriesPresent, byte batteriesAreShortTerm, ushort[] chassis, FormFactorPreference preference) =>
        FormFactorClassifier.Classify(new(role, capabilitiesAvailable && lidPresent != 0,
            capabilitiesAvailable && batteriesPresent != 0, capabilitiesAvailable && batteriesAreShortTerm != 0, chassis), preference);

    internal static ushort[] ReadChassis(Func<ushort[]> read, IActionLog log)
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            log.Warning($"Win32_SystemEnclosure.ChassisTypes: {error.Message}");
            return [];
        }
    }

    // One-byte BOOLEAN fields, followed by BATTERY_REPORTING_SCALE[3] and five 32-bit SYSTEM_POWER_STATE values.
    // https://learn.microsoft.com/windows/win32/api/winnt/ns-winnt-system_power_capabilities
    [StructLayout(LayoutKind.Explicit, Size = 76)]
    private struct PowerCapabilities
    {
        [FieldOffset(2)] public byte LidPresent;
        [FieldOffset(30)] public byte SystemBatteriesPresent;
        [FieldOffset(31)] public byte BatteriesAreShortTerm;
    }

    // https://learn.microsoft.com/windows/win32/api/powerbase/nf-powerbase-powerdetermineplatformroleex
    [DllImport("powrprof.dll", ExactSpelling = true)]
    private static extern int PowerDeterminePlatformRoleEx(uint version);

    // https://learn.microsoft.com/windows/win32/api/powerbase/nf-powerbase-callntpowerinformation
    [DllImport("powrprof.dll", ExactSpelling = true)]
    private static extern int CallNtPowerInformation(int level, IntPtr input, uint inputLength, out PowerCapabilities output, uint outputLength);

    [StructLayout(LayoutKind.Sequential)]
    private struct SystemPowerStatus
    {
        public byte ACLineStatus, BatteryFlag;
        public byte BatteryPercent;
        public byte Reserved;
        public int BatteryLifeSeconds, BatteryFullLifeSeconds;
    }

    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern bool GetSystemPowerStatus(out SystemPowerStatus status);
}
