using System.ComponentModel;
using System.Globalization;
using System.Management;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal interface IRepairCommandSystem
{
    string Run(string executable, params string[] arguments);
    bool IsElevated();
    int? ReadTcpValue(string query, string property);
}

internal sealed class WindowsRepairCommandSystem : IRepairCommandSystem
{
    public static readonly WindowsRepairCommandSystem Instance = new();
    private WindowsRepairCommandSystem() { }

    public string Run(string executable, params string[] arguments) => WindowsCommand.Run(executable, arguments);

    public bool IsElevated()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator);
    }

    public int? ReadTcpValue(string query, string property) => Wmi.Query(query,
        item => (int?)Convert.ToInt32(item[property] ?? -1, CultureInfo.InvariantCulture), @"root\StandardCimv2").FirstOrDefault();
}

/// <summary>Boot entry of the running Windows ({current}) through bcdedit. Reading and writing need administrator.</summary>
internal sealed partial class WindowsBcdStore(IRepairCommandSystem system) : IBcdStore
{
    public BcdState Read(string element)
    {
        string output;
        try
        {
            output = system.Run("bcdedit.exe", "/enum", "{current}");
        }
        catch (Win32Exception) when (!system.IsElevated())
        {
            throw new UnauthorizedAccessException(global::NovaisBoost.Core.Strings.T("legacy.744833f568b515de"));
        }
        return Parse(output, element);
    }

    internal static BcdState Parse(string output, string element)
    {
        // Element names are not translated by bcdedit; boolean values are ("Yes" / "Sim" / "Ja"...).
        foreach (var line in output.Split('\n'))
        {
            var match = ElementLine().Match(line.TrimEnd());
            if (match.Success && string.Equals(match.Groups[1].Value, element, StringComparison.OrdinalIgnoreCase))
                return new BcdState(Canonical(match.Groups[2].Value.Trim()));
        }
        return new BcdState(null);
    }

    public void Write(string element, BcdState state)
    {
        if (state.Value is null)
            system.Run("bcdedit.exe", "/deletevalue", "{current}", element);
        else
            system.Run("bcdedit.exe", "/set", "{current}", element, state.Value);
    }

    internal static string Canonical(string value) => value.ToLowerInvariant() switch
    {
        "yes" or "sim" or "ja" or "oui" or "sí" or "si" or "true" or "on" => "yes",
        "no" or "não" or "nao" or "nein" or "non" or "false" or "off" => "no",
        var other => other
    };

    [GeneratedRegex(@"^([a-z][a-z0-9]+)\s{2,}(\S.*)$", RegexOptions.IgnoreCase)]
    private static partial Regex ElementLine();
}

/// <summary>Paging file through WMI: Win32_ComputerSystem.AutomaticManagedPagefile and Win32_PageFileSetting.</summary>
internal sealed class WindowsPagefile : IPagefile
{
    public PagefileState Read()
    {
        var automatic = Wmi.Query("SELECT AutomaticManagedPagefile FROM Win32_ComputerSystem", item => item["AutomaticManagedPagefile"] is true).FirstOrDefault();
        var files = Wmi.Query("SELECT Name, InitialSize, MaximumSize FROM Win32_PageFileSetting", item => new PagefileSetting(
            ((string?)item["Name"] ?? "?").Trim(), Convert.ToUInt32(item["InitialSize"] ?? 0u, CultureInfo.InvariantCulture), Convert.ToUInt32(item["MaximumSize"] ?? 0u, CultureInfo.InvariantCulture)));
        return new PagefileState(automatic, automatic ? [] : files);
    }

    public void Write(PagefileState state)
    {
        var scope = new ManagementScope(@"root\cimv2", new ConnectionOptions { EnablePrivileges = true });
        using (var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM Win32_ComputerSystem")))
        using (var results = searcher.Get())
        {
            foreach (ManagementObject computer in results)
            {
                using (computer)
                {
                    computer["AutomaticManagedPagefile"] = state.SystemManaged;
                    computer.Put();
                }
            }
        }
        if (state.SystemManaged)
            return;

        using (var searcher = new ManagementObjectSearcher(scope, new ObjectQuery("SELECT * FROM Win32_PageFileSetting")))
        using (var results = searcher.Get())
        {
            foreach (ManagementObject setting in results)
            {
                using (setting)
                    setting.Delete();
            }
        }
        using var type = new ManagementClass(scope, new ManagementPath("Win32_PageFileSetting"), null);
        foreach (var file in state.Files)
        {
            using var instance = type.CreateInstance();
            instance["Name"] = file.Path;
            instance["InitialSize"] = file.InitialMb;
            instance["MaximumSize"] = file.MaximumMb;
            instance.Put();
        }
    }
}

/// <summary>
/// Global TCP settings. Prefer locale-independent WMI. Fall back to recognized netsh output, and fail closed on unknown values.
/// </summary>
internal sealed class WindowsTcpSettings(IRepairCommandSystem system) : ITcpSettings
{
    private static readonly string[] AutoTuningLevels = ["disabled", "highlyrestricted", "restricted", "normal", "experimental"];

    public TcpState Read(string setting)
    {
        var key = setting.ToLowerInvariant();
        string? value;
        try
        {
            value = key switch
            {
                "autotuninglevel" => AutoTuningLevel(system.ReadTcpValue(
                    "SELECT AutoTuningLevelLocal FROM MSFT_NetTCPSetting WHERE SettingName = 'Internet'", "AutoTuningLevelLocal")),
                "rss" => system.ReadTcpValue("SELECT ReceiveSideScaling FROM MSFT_NetOffloadGlobalSetting", "ReceiveSideScaling")
                    switch { 1 => "enabled", 0 => "disabled", _ => null },
                _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.ef7417ea0c6e3b8d", ((object?)(setting) ?? string.Empty)))
            };
        }
        catch (Exception error) when (error is ManagementException or COMException or UnauthorizedAccessException or TimeoutException)
        {
            value = null;
        }
        value ??= ParseGlobal(system.Run("netsh.exe", "int", "tcp", "show", "global"), key);
        return value is not null ? new TcpState(value) : throw new InvalidDataException(Strings.T("cli.tcpUnreadable", key));
    }

    private static string? AutoTuningLevel(int? level) => level is int value && value >= 0 && value < AutoTuningLevels.Length
        ? AutoTuningLevels[value] : null;

    internal static string? ParseGlobal(string output, string setting)
    {
        var (labels, values) = setting.ToLowerInvariant() switch
        {
            "autotuninglevel" => (Strings.Languages.Select(language => Strings.ForLanguage(language, "legacy.cbd53ba246d58f1a")).ToArray(), AutoTuningLevels),
            "rss" => (Strings.Languages.Select(language => Strings.ForLanguage(language, "legacy.fc6ebe0750fe34fc")).ToArray(), new[] { "enabled", "disabled" }),
            _ => (Array.Empty<string>(), Array.Empty<string>())
        };
        foreach (var line in output.Split('\n'))
        {
            var parts = line.Split(':', 2, StringSplitOptions.TrimEntries);
            if (parts.Length == 2 && labels.Select(NormalizeLabel).Contains(NormalizeLabel(parts[0]), StringComparer.OrdinalIgnoreCase))
                return values.FirstOrDefault(value => value.Equals(parts[1], StringComparison.OrdinalIgnoreCase));
        }
        return null;
    }

    private static string NormalizeLabel(string label) => string.Concat(label.Where(char.IsLetterOrDigit));

    public void Write(string setting, TcpState state)
    {
        if (state.Value == "desconhecido")
            throw new InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.5fe7ce0788ef23d6", ((object?)(setting) ?? string.Empty)));
        system.Run("netsh.exe", "int", "tcp", "set", "global", $"{setting.ToLowerInvariant()}={state.Value.ToLowerInvariant()}");
    }
}
