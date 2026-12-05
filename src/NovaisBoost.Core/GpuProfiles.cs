namespace NovaisBoost.Core;

/// <summary>
/// NVIDIA driver settings per game (F16.1). Setting ids were checked against the installed driver with
/// NvAPI_DRS_GetSettingNameFromId; values only where NVIDIA's own profiles confirm them.
/// </summary>
public static class NvidiaProfiles
{
    /// <summary>"Power management mode"; 1 = prefer maximum performance (the value NVIDIA's predefined CS2 profile uses).</summary>
    public const uint PowerManagementMode = 0x1057EB71, PreferMaximumPerformance = 1;

    /// <summary>"Frame Rate Limiter" (Max Frame Rate). The value is the FPS cap.</summary>
    public const uint FrameRateLimiter = 0x10835002;

    /// <summary>
    /// For each game: power mode at maximum performance in the game's own profile (documented NVIDIA option), and,
    /// with a VRR frame cap, the driver frame limiter as an alternative to the in-game cap (experimental: the value
    /// format was not confirmed against the driver).
    /// </summary>
    public static IReadOnlyList<TweakDefinition> Build(IEnumerable<InstalledGame> games, int? frameCap)
    {
        var tweaks = new List<TweakDefinition>();
        foreach (var group in games.Where(game => game.Game.Id != "obs").GroupBy(game => game.Game.Id))
        {
            var game = group.First().Game;
            var exes = group.Select(item => WindowsPath.GetFileName(item.ExecutablePath)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
            var compat = new TweakCompatibility(["gpu-nvidia"], []);
            tweaks.Add(new TweakDefinition($"nvidia-profile-{game.Id}", global::NovaisBoost.Core.Strings.T("legacy.4e27284506567129", ((object?)(game.Name) ?? string.Empty)),
                global::NovaisBoost.Core.Strings.T("legacy.01ffe236fda9aac4", ((object?)(game.Name) ?? string.Empty), ((object?)(string.Join(", ", exes)) ?? string.Empty)) +
                global::NovaisBoost.Core.Strings.T("legacy.f1d992ad5586c6e5"),
                global::NovaisBoost.Core.Strings.T("legacy.c18160c21dea3701", ((object?)(game.Name) ?? string.Empty)), TweakLevel.Safe, TweakEvidence.Documented, global::NovaisBoost.Core.Strings.T("legacy.b61cb432e9c2e40f"), false,
                new TweakCompatibility(["desktop", "gpu-nvidia"], []),
                exes.Select(exe => (TweakAction)new NvidiaProfileAction(exe, PowerManagementMode, "Power management mode", PreferMaximumPerformance)).ToArray()));
            if (frameCap is { } cap)
                tweaks.Add(new TweakDefinition($"nvidia-fps-limit-{game.Id}", global::NovaisBoost.Core.Strings.T("legacy.c02b9ce0a17aaac6", ((object?)(cap) ?? string.Empty), ((object?)(game.Name) ?? string.Empty)),
                    global::NovaisBoost.Core.Strings.T("legacy.d9453b878c3cc381", ((object?)(game.Name) ?? string.Empty), ((object?)(cap) ?? string.Empty)) +
                    global::NovaisBoost.Core.Strings.T("legacy.7e7a7da6f4857371"),
                    global::NovaisBoost.Core.Strings.T("legacy.c18160c21dea3701", ((object?)(game.Name) ?? string.Empty)), TweakLevel.Safe, TweakEvidence.Experimental, global::NovaisBoost.Core.Strings.T("legacy.b661aa7494c524af"), false, compat,
                    exes.Select(exe => (TweakAction)new NvidiaProfileAction(exe, FrameRateLimiter, "Frame Rate Limiter", (uint)cap)).ToArray()));
        }
        return tweaks;
    }
}

/// <summary>Radeon Software settings for competitive play (F16.2), applied only where ADLX is available.</summary>
public static class AmdProfiles
{
    public static TweakDefinition Competitive()
    {
        var profile = TweakCatalog.LoadRadeonProfile();
        return profile with { Name = Strings.T(profile.Name), Description = Strings.T(profile.Description), Risk = Strings.T(profile.Risk) };
    }
}
