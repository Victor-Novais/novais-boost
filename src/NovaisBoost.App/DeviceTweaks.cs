using System.Text.RegularExpressions;
using Microsoft.Win32;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>
/// Tweaks generated from this PC's real devices and games (paths differ on every machine).
/// They go through the same engine, review and backup as the catalog tweaks.
/// </summary>
internal sealed class DeviceTweaks(IActionLog log)
{
    private const string NetClass = @"SYSTEM\CurrentControlSet\Control\Class\{4d36e972-e325-11ce-bfc1-08002be10318}";
    private static readonly TweakCompatibility None = new([], []);
    private static readonly Lazy<IReadOnlyList<TweakDefinition>> MsiTemplates = new(TweakCatalog.LoadDynamicTemplates);

    /// <summary>Network adapter keywords that save power at the cost of latency, and the value that turns them off.</summary>
    private static readonly (string Keyword, string Off)[] NicPowerKeywords =
    [
        ("*EEE", "0"), ("EEELinkAdvertisement", "0"), ("AdvancedEEE", "0"), ("EnableGreenEthernet", "0"), ("GigaLite", "0"),
        ("PowerSavingMode", "0"), ("AutoPowerSaveModeEnabled", "0"), ("*SelectiveSuspend", "0"), ("ULPMode", "0"),
        ("EnableConnectedPowerGating", "0"), ("EnableDynamicPowerGating", "0"), ("EnablePowerManagement", "0")
    ];

    public IReadOnlyList<TweakDefinition> Generate(IReadOnlyList<InstalledGame> games, HardwareSnapshot pc)
    {
        var tweaks = new List<TweakDefinition>();
        void Add(string name, Func<TweakDefinition?> build)
        {
            try
            {
                if (build() is { } tweak)
                    tweaks.Add(tweak);
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                log.Warning($"Ajuste dinâmico '{name}' indisponível: {error.Message}");
            }
        }

        tweaks.AddRange(Try(MsiMode) ?? []);
        Add("nic-power", () => NicKeywords("nic-power", global::NovaisBoost.Core.Strings.T("legacy.53a6a19e409c997a"),
            global::NovaisBoost.Core.Strings.T("legacy.6dc63910568261d8"),
            TweakLevel.Competitive, NicPowerKeywords, includePnpCapabilities: true));
        Add("nic-interrupt-moderation", () => NicKeywords("nic-interrupt-moderation", global::NovaisBoost.Core.Strings.T("legacy.bd662364b7c72151"),
            global::NovaisBoost.Core.Strings.T("legacy.8b0b35bb9f5f505d"),
            TweakLevel.Extreme, [("*InterruptModeration", "0")], includePnpCapabilities: false));
        var playable = games.Where(game => game.Game.Id != "obs").ToArray();
        Add("games-gpu-preference", () => GpuPreference(games, pc));
        Add("games-qos", () => Qos(playable));
        Add("audio-enhancements", AudioEnhancements);
        foreach (var device in Try(DisplayAudio) ?? [])
            tweaks.Add(device);
        return tweaks;
    }

    private static IReadOnlyList<TweakDefinition> MsiMode()
    {
        var devices = Wmi.Query("SELECT PNPDeviceID, Name, PNPClass, CompatibleID FROM Win32_PnPEntity WHERE PNPDeviceID LIKE 'PCI\\\\%'",
            item => (Id: item["PNPDeviceID"] as string, Name: (item["Name"] as string ?? "?").Trim(), Class: item["PNPClass"] as string,
                CompatibleIds: item["CompatibleID"] as string[] ?? []));
        var templates = MsiTemplates.Value.ToDictionary(tweak => tweak.Id);
        var pathTemplate = ((RegistryAction)templates["msi-mode"].Actions.Single()).Path;
        var eligible = new List<(string TweakId, string Path, string Name)>();
        foreach (var (id, name, deviceClass, compatibleIds) in devices.DistinctBy(device => device.Id, StringComparer.OrdinalIgnoreCase))
        {
            if (id is null || MsiModeRules.TweakFor(true, null, deviceClass, compatibleIds) is null)
                continue;
            var path = pathTemplate.Replace("{deviceId}", id, StringComparison.Ordinal);
            using var key = Registry.LocalMachine.OpenSubKey(path);
            var current = key?.GetValue("MSISupported", null, RegistryValueOptions.DoNotExpandEnvironmentNames);
            if (MsiModeRules.TweakFor(key is not null, current, deviceClass, compatibleIds) is { } tweakId)
                eligible.Add((tweakId, path, name));
        }
        return eligible.GroupBy(device => device.TweakId).Select(group =>
        {
            var template = templates[group.Key];
            var action = (RegistryAction)template.Actions.Single();
            return template with
            {
                Description = $"{template.Description} {Strings.T("device.targets", string.Join(", ", group.Select(device => device.Name)))}",
                Actions = group.Select(device => (TweakAction)(action with { Path = device.Path })).ToArray()
            };
        }).ToArray();
    }

    private static TweakDefinition? NicKeywords(string id, string name, string description, TweakLevel level,
        (string Keyword, string Off)[] keywords, bool includePnpCapabilities)
    {
        using var root = Registry.LocalMachine.OpenSubKey(NetClass);
        if (root is null)
            return null;
        var actions = new List<TweakAction>();
        var adapters = new List<string>();
        foreach (var sub in root.GetSubKeyNames().Where(sub => Regex.IsMatch(sub, @"^\d{4}$")))
        {
            RegistryKey? adapter;
            try
            {
                adapter = root.OpenSubKey(sub);
            }
            catch (System.Security.SecurityException)
            {
                continue;
            }
            using (adapter)
            {
                // NCF_PHYSICAL (0x4): skip virtual adapters (VPN, Hyper-V, WSL).
                if (adapter?.GetValue("Characteristics") is not int characteristics || (characteristics & 0x4) == 0)
                    continue;
                var path = $@"{NetClass}\{sub}";
                var before = actions.Count;
                foreach (var (keyword, off) in keywords)
                    if (adapter.GetValue(keyword) is string current && current != off)
                        actions.Add(new RegistryAction(RegistryHiveName.LocalMachine, path, keyword, RegistryOperation.Set,
                            RegistryValue.From(RegistryValueType.String, off)));
                if (includePnpCapabilities && adapter.GetValue("PnPCapabilities") is not 24)
                    actions.Add(Dword(RegistryHiveName.LocalMachine, path, "PnPCapabilities", 24));
                if (actions.Count > before)
                    adapters.Add(adapter.GetValue("DriverDesc") as string ?? sub);
            }
        }
        return actions.Count == 0 ? null : BuildNicTweak(id, name, description, level, actions.ToArray(), adapters);
    }

    internal static TweakDefinition BuildNicTweak(string id, string name, string description, TweakLevel level, TweakAction[] actions, IReadOnlyList<string> adapters) =>
        new(id, name, $"{description} Adaptadores: {string.Join(", ", adapters)}.",
            "Rede", level, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.46c0552773aa74e0"), true,
            new TweakCompatibility(["laptop-ac-only"], []), actions);

    internal static TweakDefinition? GpuPreference(IReadOnlyList<InstalledGame> games, HardwareSnapshot pc)
    {
        if (games.Count == 0 || !pc.Gpus.Any(gpu => gpu.IsDiscrete))
            return null;
        var actions = games.Select(game => (TweakAction)new RegistryAction(RegistryHiveName.CurrentUser,
                @"Software\Microsoft\DirectX\UserGpuPreferences", game.ExecutablePath, RegistryOperation.Set,
                RegistryValue.From(RegistryValueType.String, "GpuPreference=2;")))
            .DistinctBy(action => ((RegistryAction)action).ValueName, StringComparer.OrdinalIgnoreCase).ToArray();
        return new TweakDefinition("games-gpu-preference", global::NovaisBoost.Core.Strings.T("legacy.2c8e166e025377b3"),
            global::NovaisBoost.Core.Strings.T("legacy.a29a67a3d9402e4d", ((object?)(string.Join(", ", games.Select(game => game.Game.Name).Distinct())) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.b1c4a9224dbc0aab"),
            "Jogos", TweakLevel.Safe, TweakEvidence.Documented, "Nenhum.", false, new TweakCompatibility(["desktop", "gpu-discrete"], []), actions);
    }

    private static TweakDefinition? Qos(InstalledGame[] games) => BuildQos(games);

    internal static TweakDefinition? BuildQos(IReadOnlyList<InstalledGame> games)
    {
        if (games.Count == 0)
            return null;
        var actions = new List<TweakAction>
        {
            new RegistryAction(RegistryHiveName.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\QoS", global::NovaisBoost.Core.Strings.T("legacy.f3da4fb2423d3709"),
                RegistryOperation.Set, RegistryValue.From(RegistryValueType.String, "1"))
        };
        foreach (var exe in games.Select(game => Path.GetFileName(game.ExecutablePath)).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var key = $@"SOFTWARE\Policies\Microsoft\Windows\QoS\NOVAIS boost {Path.GetFileNameWithoutExtension(exe)}";
            foreach (var (name, value) in new[]
            {
                ("Version", "1.0"), ("Application Name", exe), ("Protocol", "*"), ("Local Port", "*"), ("Local IP", "*"),
                ("Local IP Prefix Length", "*"), ("Remote Port", "*"), ("Remote IP", "*"), ("Remote IP Prefix Length", "*"),
                ("DSCP Value", "46"), ("Throttle Rate", "-1")
            })
                actions.Add(new RegistryAction(RegistryHiveName.LocalMachine, key, name, RegistryOperation.Set, RegistryValue.From(RegistryValueType.String, value)));
        }
        return new TweakDefinition("games-qos", global::NovaisBoost.Core.Strings.T("legacy.208657a66c68beca"),
            global::NovaisBoost.Core.Strings.T("legacy.6713ae8099602acd"),
            "Rede", TweakLevel.Competitive, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.3be18175e952ef5c"), true, None, actions.ToArray());
    }

    private T? Try<T>(Func<T> read) where T : class
    {
        try
        {
            return read();
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            log.Warning($"Ajuste dinâmico indisponível: {error.Message}");
            return null;
        }
    }

    private const string RenderKey = @"SOFTWARE\Microsoft\Windows\CurrentVersion\MMDevices\Audio\Render";

    /// <summary>PKEY_AudioEndpoint_Disable_SysFx: 1 turns off "audio enhancements" (Settings → Sound → device → Audio enhancements).</summary>
    private const string DisableSysFx = "{1da5d803-d492-4edd-8c23-e0c0ffee7f0e},5";

    /// <summary>F19: audio enhancements off on every active playback device that has them.</summary>
    private static TweakDefinition? AudioEnhancements()
    {
        using var render = Registry.LocalMachine.OpenSubKey(RenderKey);
        return BuildAudioEnhancements(render?.GetSubKeyNames() ?? [], endpoint =>
        {
            using var key = render!.OpenSubKey(endpoint);
            if (key?.GetValue("DeviceState") is not 1)
                return false;
            using var fx = key.OpenSubKey("FxProperties", RegistryKeyPermissionCheck.ReadWriteSubTree,
                System.Security.AccessControl.RegistryRights.QueryValues | System.Security.AccessControl.RegistryRights.SetValue);
            return fx is not null && fx.GetValue(DisableSysFx) is not 1;
        });
    }

    internal static TweakDefinition? BuildAudioEnhancements(IEnumerable<string> endpoints, Func<string, bool> canAdjust)
    {
        bool CanAdjust(string endpoint)
        {
            try { return canAdjust(endpoint); }
            catch (Exception error) when (error is UnauthorizedAccessException or System.Security.SecurityException) { return false; }
        }

        var actions = endpoints.Where(CanAdjust).Select(endpoint =>
            Dword(RegistryHiveName.LocalMachine, $@"{RenderKey}\{endpoint}\FxProperties", DisableSysFx, 1)).ToArray();
        return actions.Length == 0 ? null : new TweakDefinition("audio-enhancements-off", global::NovaisBoost.Core.Strings.T("legacy.d88c02ebfc8a8e0d"),
            global::NovaisBoost.Core.Strings.T("legacy.aa3321f2f25385bb") +
            global::NovaisBoost.Core.Strings.T("legacy.c0af1789e03171ba"),
            "Áudio", TweakLevel.Competitive, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.2cee28b6ce3558de"), false, None, actions);
    }

    /// <summary>F19: HDMI/DisplayPort audio of the graphics card, one tweak each (custom list: only if you do not use the monitor speakers).</summary>
    private static IReadOnlyList<TweakDefinition> DisplayAudio() => BuildDisplayAudio(Wmi.Query(
            "SELECT PNPDeviceID, Name FROM Win32_PnPEntity WHERE PNPClass = 'MEDIA'",
            item => (Id: item["PNPDeviceID"] as string, Name: (item["Name"] as string ?? "?").Trim()))
        );

    internal static IReadOnlyList<TweakDefinition> BuildDisplayAudio(IEnumerable<(string? Id, string Name)> devices) => devices
        .Where(device => device.Id is not null && Regex.IsMatch(device.Name, @"NVIDIA High Definition Audio|AMD High Definition Audio|Intel\(R\) Display Audio|HDMI|DisplayPort", RegexOptions.IgnoreCase))
        .Select((device, index) => new TweakDefinition($"display-audio-off-{index + 1}", $"Desativar {device.Name}",
            global::NovaisBoost.Core.Strings.T("legacy.bacd32b6caf4afcd", ((object?)(device.Name) ?? string.Empty)) +
            global::NovaisBoost.Core.Strings.T("legacy.78a809e89abb6494"),
            "Áudio", TweakLevel.Extreme, TweakEvidence.Experimental, global::NovaisBoost.Core.Strings.T("legacy.7a677a47ebf7533c"), false, None,
            [new DeviceAction(device.Id!, device.Name ?? string.Empty, false)]))
        .ToArray();

    private static RegistryAction Dword(RegistryHiveName hive, string path, string name, int value) =>
        new(hive, path, name, RegistryOperation.Set, RegistryValue.From(RegistryValueType.Dword, value));
}
