namespace NovaisBoost.Core;

/// <summary>How much of the app a Windows build may use.</summary>
public enum WindowsSupportLevel
{
    /// <summary>Older than Windows 10 21H2/LTSC 2021: nothing but the doctor runs.</summary>
    Unsupported,
    /// <summary>Windows 10 22H2 or LTSC 2021: read-only modes only, until the product decision P-08 says otherwise.</summary>
    ReadOnly,
    /// <summary>Windows 11: every mode.</summary>
    Full
}

/// <summary>Windows family and support level by build number (F29.1, F29.6).</summary>
public static class WindowsSupport
{
    /// <summary>First Windows 11 build (21H2).</summary>
    public const int Windows11Build = 22000;

    /// <summary>
    /// Lowest build for the read-only modes: Windows 10 21H2 (19044), the base of Enterprise LTSC 2021 and IoT Enterprise
    /// LTSC 2021, still supported until 2027 and 2032. Windows 10 22H2 is 19045.
    /// </summary>
    public const int Windows10ReadOnlyMinimumBuild = 19044;

    /// <summary>Microsoft ended Windows 10 support (Home, Pro, Education, Enterprise 22H2) on 14 Oct 2025.</summary>
    public static readonly DateOnly Windows10EndOfSupport = new(2025, 10, 14);

    public static string Family(int build) => build >= Windows11Build ? "win11" : "win10";

    public static WindowsSupportLevel Level(int build) => build switch
    {
        >= Windows11Build => WindowsSupportLevel.Full,
        >= Windows10ReadOnlyMinimumBuild => WindowsSupportLevel.ReadOnly,
        _ => WindowsSupportLevel.Unsupported
    };

    /// <summary>Warning shown in read-only modes on Windows 10; null on Windows 11.</summary>
    public static string? Notice(int build) => Level(build) switch
    {
        WindowsSupportLevel.Full => null,
        WindowsSupportLevel.ReadOnly => Strings.T("windows10.readOnly", Windows10EndOfSupport),
        _ => Strings.T("windows.unsupported", build)
    };
}
