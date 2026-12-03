namespace NovaisBoost.Core;

public enum FormFactor { Unknown, Desktop, Laptop }
public enum FormFactorPreference { Auto, Desktop, Laptop }
public enum PlatformRole { Unknown, Desktop, Mobile, Workstation, Slate }

public sealed record FormFactorSignals(PlatformRole Role, bool LidPresent, bool BatteryPresent, bool BatteryIsShortTerm,
    IReadOnlyList<ushort> ChassisTypes);
public sealed record FormFactorDecision(FormFactor Value, string Source, bool DesktopOverrideIgnored = false);

public static class FormFactorClassifier
{
    public static FormFactorDecision Classify(FormFactorSignals signals, FormFactorPreference preference = FormFactorPreference.Auto)
    {
        var portableSource = signals.LidPresent ? "SystemPowerCapabilities.LidPresent"
            : signals.BatteryPresent && !signals.BatteryIsShortTerm ? "SystemPowerCapabilities.SystemBatteriesPresent"
            : signals.ChassisTypes.Any(type => type is 8 or 9 or 10 or 11 or 14 or 30 or 31 or 32) ? "Win32_SystemEnclosure.ChassisTypes"
            : signals.Role is PlatformRole.Mobile or PlatformRole.Slate ? "PowerDeterminePlatformRoleEx" : null;
        if (portableSource is not null)
            return new(FormFactor.Laptop, portableSource, preference == FormFactorPreference.Desktop);

        if (signals.Role is PlatformRole.Desktop or PlatformRole.Workstation)
            return new(FormFactor.Desktop, "PowerDeterminePlatformRoleEx");
        if (signals.ChassisTypes.Any(type => type is 3 or 4 or 5 or 6 or 7 or 13 or 15 or 16 or 35 or 36))
            return new(FormFactor.Desktop, "Win32_SystemEnclosure.ChassisTypes");

        return preference switch
        {
            FormFactorPreference.Desktop => new(FormFactor.Desktop, "settings.json: pc.formFactor"),
            FormFactorPreference.Laptop => new(FormFactor.Laptop, "settings.json: pc.formFactor"),
            _ => new(FormFactor.Unknown, "PowerDeterminePlatformRoleEx / SystemPowerCapabilities / ChassisTypes")
        };
    }
}
