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
        Add("nic-power", () => NicKeywords("nic-power", "Placa de rede sem economia de energia",
            "Desliga Energy Efficient Ethernet, Green Ethernet e economias de energia da placa de rede, que adicionam atraso ao acordar o link.",
            TweakLevel.Competitive, NicPowerKeywords, includePnpCapabilities: true));
        Add("nic-interrupt-moderation", () => NicKeywords("nic-interrupt-moderation", "Placa de rede sem moderação de interrupções",
            "Cada pacote gera interrupção na hora, sem agrupar. Menos latência de rede, mais uso de CPU.",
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
            "Rede", level, TweakEvidence.Documented, "Baixo. O adaptador é reiniciado no próximo boot.", true,
            new TweakCompatibility(["laptop-ac-only"], []), actions);

    internal static TweakDefinition? GpuPreference(IReadOnlyList<InstalledGame> games, HardwareSnapshot pc)
    {
        if (games.Count == 0 || !pc.Gpus.Any(gpu => gpu.IsDiscrete))
            return null;
        var actions = games.Select(game => (TweakAction)new RegistryAction(RegistryHiveName.CurrentUser,
                @"Software\Microsoft\DirectX\UserGpuPreferences", game.ExecutablePath, RegistryOperation.Set,
                RegistryValue.From(RegistryValueType.String, "GpuPreference=2;")))
            .DistinctBy(action => ((RegistryAction)action).ValueName, StringComparer.OrdinalIgnoreCase).ToArray();
        return new TweakDefinition("games-gpu-preference", "Jogos e OBS sempre na GPU dedicada",
            $"Fixa {string.Join(", ", games.Select(game => game.Game.Name).Distinct())} na GPU de alto desempenho " +
            "(Configurações > Sistema > Tela > Gráficos). Evita o jogo rodar na GPU integrada.",
            "Jogos", TweakLevel.Safe, TweakEvidence.Documented, "Nenhum.", false, new TweakCompatibility(["desktop", "gpu-discrete"], []), actions);
    }

    private static TweakDefinition? Qos(InstalledGame[] games) => BuildQos(games);

    internal static TweakDefinition? BuildQos(IReadOnlyList<InstalledGame> games)
    {
        if (games.Count == 0)
            return null;
        var actions = new List<TweakAction>
        {
            new RegistryAction(RegistryHiveName.LocalMachine, @"SYSTEM\CurrentControlSet\Services\Tcpip\QoS", "Do not use NLA",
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
        return new TweakDefinition("games-qos", "Prioridade de rede (QoS) para os jogos",
            "Marca os pacotes dos jogos com DSCP 46 (tráfego em tempo real). Roteadores com QoS/WMM priorizam esses pacotes.",
            "Rede", TweakLevel.Competitive, TweakEvidence.Documented, "Nenhum. Roteadores sem QoS ignoram a marcação.", true, None, actions.ToArray());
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
        return actions.Length == 0 ? null : new TweakDefinition("audio-enhancements-off", "Áudio sem \"melhorias\"",
            "Desliga as melhorias de áudio (equalizador, som espacial do driver, realce de graves) nos dispositivos de reprodução. " +
            "Elas adicionam processamento e atraso ao som, e mudam os passos e tiros que você ouve. Reinicie o app de áudio/jogo depois.",
            "Áudio", TweakLevel.Competitive, TweakEvidence.Documented, "Baixo. O som fica \"cru\", como o jogo o gerou.", false, None, actions);
    }

    /// <summary>F19: HDMI/DisplayPort audio of the graphics card, one tweak each (custom list: only if you do not use the monitor speakers).</summary>
    private static IReadOnlyList<TweakDefinition> DisplayAudio() => BuildDisplayAudio(Wmi.Query(
            "SELECT PNPDeviceID, Name FROM Win32_PnPEntity WHERE PNPClass = 'MEDIA'",
            item => (Id: item["PNPDeviceID"] as string, Name: (item["Name"] as string ?? "?").Trim()))
        );

    internal static IReadOnlyList<TweakDefinition> BuildDisplayAudio(IEnumerable<(string? Id, string Name)> devices) => devices
        .Where(device => device.Id is not null && Regex.IsMatch(device.Name, @"NVIDIA High Definition Audio|AMD High Definition Audio|Intel\(R\) Display Audio|HDMI|DisplayPort", RegexOptions.IgnoreCase))
        .Select((device, index) => new TweakDefinition($"display-audio-off-{index + 1}", $"Desativar {device.Name}",
            $"Desativa a saída de áudio HDMI/DisplayPort \"{device.Name}\" no Gerenciador de Dispositivos. Use só se o som não sai pelo monitor/TV: " +
            "evita o Windows ou o jogo trocarem a saída sozinhos e remove um driver a mais.",
            "Áudio", TweakLevel.Extreme, TweakEvidence.Experimental, "Baixo. O som pelo monitor/TV deixa de funcionar até reverter.", false, None,
            [new DeviceAction(device.Id!, device.Name, false)]))
        .ToArray();

    private static RegistryAction Dword(RegistryHiveName hive, string path, string name, int value) =>
        new(hive, path, name, RegistryOperation.Set, RegistryValue.From(RegistryValueType.Dword, value));
}
