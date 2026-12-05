using System.Text.Json;
using System.Text.Json.Serialization;

namespace NovaisBoost.Core;

public enum TweakLevel { Safe, Competitive, Extreme }
public enum RegistryHiveName { CurrentUser, LocalMachine }
public enum RegistryOperation { Set, Delete }
public enum RegistryValueType { String, ExpandString, Dword, Qword, MultiString, Binary, None }
public enum ServiceStartup { Automatic, AutomaticDelayed, Manual, Disabled }
public enum TaskSetting { Enabled, Disabled }

/// <summary>How the effect of a tweak is known.</summary>
/// <remarks>Measured: proven in a benchmark. Documented: described in official Microsoft or vendor documentation.
/// Experimental: neither; offered only in the individual (custom) list, never in a level.</remarks>
public enum TweakEvidence { Measured, Documented, Experimental }

/// <param name="Hardware">Requirement tokens checked by <see cref="Compatibility.Check"/>; a failed one blocks the tweak.</param>
/// <param name="AntiCheat">Anti-cheats that may refuse this tweak. Not a block: a warning at review when a game using one is installed.</param>
/// <param name="Os">Windows families and minimum build where the tweak was verified; null (code-built tweaks) means any supported build.</param>
public sealed record TweakCompatibility(string[] Hardware, string[] AntiCheat, OsCompatibility? Os = null)
{
    /// <summary>True when the tweak needs no check of the running Windows build or hardware.</summary>
    [JsonIgnore]
    public bool IsUnrestricted => Hardware.Length == 0 && (Os is null || Os.IsUniversal);
}

/// <param name="Windows">"win10" and/or "win11".</param>
/// <param name="MinBuild">Lowest build (e.g. 26100) where the setting exists; null when the family is enough.</param>
public sealed record OsCompatibility(string[] Windows, int? MinBuild = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Editions = null)
{
    [JsonIgnore]
    public bool IsUniversal => MinBuild is null && Editions is null && Windows.Contains("win10") && Windows.Contains("win11");
}

public sealed record TweakDefinition(
    string Id, string Name, string Description, string Category, TweakLevel Level, TweakEvidence Evidence,
    string Risk, bool RequiresReboot, TweakCompatibility Compat, TweakAction[] Actions,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] Uri? Source = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool IndividualOnly = false)
{
    [JsonIgnore] public string DisplayName => Strings.T(Name);
    [JsonIgnore] public string DisplayDescription => Strings.T(Description);
    [JsonIgnore] public string DisplayRisk => Strings.T(Risk);

    /// <summary>Only proven tweaks (measured or documented) can be part of a level.</summary>
    [JsonIgnore]
    public bool IsProven => Evidence != TweakEvidence.Experimental;
}

public static class TweakLevels
{
    /// <summary>
    /// The tweaks a level offers: everything up to that level, except experimental ones (those stay in the custom list).
    /// Local evidence can exclude a tweak that proved worse on this PC.
    /// </summary>
    /// <param name="community">An aggregate that proves a loss can exclude a tweak when there is no local result.</param>
    public static IReadOnlyList<TweakDefinition> Select(IEnumerable<TweakDefinition> tweaks, TweakLevel level, LocalEvidence? local = null,
        IReadOnlyDictionary<string, CommunityEvidence>? community = null) =>
        tweaks.Where(tweak => tweak.Level <= level && !tweak.IndividualOnly && tweak.IsProven && local?.IsWorse(tweak.Id) != true &&
            !(community?.GetValueOrDefault(tweak.Id) is { } shared && Community.IsProvenWorse(shared) && local?.Latest(tweak.Id) is null)).ToArray();

    /// <summary>Local evidence wins (it is this PC); then the community aggregate; then the catalog.</summary>
    public static bool IsProven(TweakDefinition tweak, LocalEvidence? local, IReadOnlyDictionary<string, CommunityEvidence>? community = null) =>
        (local?.Effective(tweak) ?? tweak.Evidence) != TweakEvidence.Experimental ||
        local?.Latest(tweak.Id) is null && community?.GetValueOrDefault(tweak.Id) is { } shared && Community.IsProven(shared);
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RegistryAction), "registry")]
[JsonDerivedType(typeof(ServiceAction), "service")]
[JsonDerivedType(typeof(PowerAction), "powercfg")]
[JsonDerivedType(typeof(ScheduledTaskAction), "scheduledTask")]
[JsonDerivedType(typeof(PowerPlanAction), "powerPlan")]
[JsonDerivedType(typeof(NvidiaSettingAction), "nvidiaSetting")]
[JsonDerivedType(typeof(DnsAction), "dns")]
[JsonDerivedType(typeof(BcdAction), "bcd")]
[JsonDerivedType(typeof(PagefileAction), "pagefile")]
[JsonDerivedType(typeof(TcpGlobalAction), "tcpGlobal")]
[JsonDerivedType(typeof(ConfigFileAction), "configFile")]
[JsonDerivedType(typeof(NvidiaProfileAction), "nvidiaProfile")]
[JsonDerivedType(typeof(AmdSettingAction), "amdSetting")]
[JsonDerivedType(typeof(DefenderExclusionAction), "defenderExclusion")]
[JsonDerivedType(typeof(AppxPackageAction), "appxPackage")]
[JsonDerivedType(typeof(SystemFeatureAction), "systemFeature")]
[JsonDerivedType(typeof(DirectXSettingAction), "directxSetting")]
[JsonDerivedType(typeof(DeviceAction), "device")]
[JsonDerivedType(typeof(DisplayRefreshMaxAction), "displayRefreshMax")]
[JsonDerivedType(typeof(ShaderCacheAction), "shaderCache")]
public abstract record TweakAction
{
    internal abstract string Target { get; }
    internal virtual string Identity => Target;
}

/// <param name="Accept">Other values that already satisfy the tweak (e.g. a stricter setting made by the user).</param>
/// <param name="AcceptRange">A DWORD/QWORD inside this range already satisfies the tweak (repairs: only fix values out of range).</param>
/// <param name="AcceptIfBitsClear">A DWORD with none of these bits set already satisfies the tweak.</param>
/// <param name="OnlyIfValueMissing">Set a missing value in an existing key, and preserve subsequent changes made elsewhere.</param>
public sealed record RegistryAction(
    RegistryHiveName Hive, string Path, string ValueName, RegistryOperation Operation,
    RegistryValue? Expected, RegistryValue[]? Accept = null, NumberRange? AcceptRange = null, long? AcceptIfBitsClear = null,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)] bool OnlyIfValueMissing = false) : TweakAction
{
    internal bool MayRestore(SettingState current)
    {
        // Backups from before F25 did not mark their MSI actions as conditional.
        if (ValueName.Equals("MSISupported", StringComparison.OrdinalIgnoreCase) &&
            Path.EndsWith(@"\Interrupt Management\MessageSignaledInterruptProperties", StringComparison.OrdinalIgnoreCase) &&
            current is RegistryState { Value: { Kind: RegistryValueType.Dword } msi } && msi.Value.TryGetInt32(out var value) && value == 0)
            return false;
        return !OnlyIfValueMissing || current is RegistryState { Value: { } registryValue } && Expected?.Matches(registryValue) == true;
    }

    /// <summary>True when <paramref name="current"/> already satisfies the tweak through Accept, AcceptRange or AcceptIfBitsClear.</summary>
    public bool Accepts(RegistryValue current)
    {
        if (Accept?.Any(value => value.Matches(current)) == true)
            return true;
        if (current.Kind is not (RegistryValueType.Dword or RegistryValueType.Qword) || !current.Value.TryGetInt64(out var number))
            return false;
        if (current.Kind == RegistryValueType.Dword)
            number = unchecked((uint)(int)number);
        return AcceptRange is { } range && number >= range.Min && number <= range.Max ||
            AcceptIfBitsClear is { } mask && (number & mask) == 0;
    }

    internal override string Target => $@"{Key} [{(ValueName.Length == 0 ? "(Padrão)" : ValueName)}]";
    internal override string Identity => $"{Key}\0{ValueName}";
    internal string Key => $@"{(Hive == RegistryHiveName.CurrentUser ? "HKCU" : "HKLM")}\{Path}";
}

/// <param name="Accept">Startup types that already satisfy the action (repairs: only fix a service that is disabled).</param>
public sealed record ServiceAction(string Name, ServiceStartup Expected, ServiceStartup[]? Accept = null) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.e79abac5f69a611f", Name);
}

public sealed record PowerAction(Guid Expected) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.73d291e5b1ca7ae7");
}

public sealed record ScheduledTaskAction(string Path, TaskSetting Expected) : TweakAction
{
    internal override string Target => $"Tarefa {Path}";
}

public sealed record PowerSettingValue(Guid Subgroup, Guid Setting, uint Ac, uint Dc);

/// <summary>A DWORD setting in the NVIDIA driver's global (base) profile.</summary>
public sealed record NvidiaSettingAction(uint SettingId, string Name, uint Expected) : TweakAction
{
    internal override string Target => $"NVIDIA: {Name}";
    internal override string Identity => $"nvidia:{SettingId:X8}";
}

/// <summary>IPv4 DNS servers of one network adapter. An empty list means "automatic (DHCP)".</summary>
public sealed record DnsAction(Guid InterfaceId, string Alias, string[] Servers) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.89cacffcad53591f", Alias);
    internal override string Identity => $"dns:{InterfaceId:D}";
}

/// <summary>Inclusive range used by <see cref="RegistryAction.AcceptRange"/>. DWORDs are compared as unsigned.</summary>
public sealed record NumberRange(long Min, long Max);

/// <summary>
/// One element of the boot entry of the running Windows ({current}), through bcdedit. Expected null = element removed
/// (the Windows default). Boolean values are kept as "yes"/"no" whatever the language of Windows.
/// </summary>
public sealed record BcdAction(string Element, string? Expected,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] string[]? Accept = null) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.a9626793920c7ec2", Element);
    internal override string Identity => $"bcd:{Element.ToLowerInvariant()}";
}

/// <summary>
/// The paging file. SystemManaged true = "managed by the system". A manual paging file that exists is left alone:
/// the repair only acts when there is no paging file at all.
/// </summary>
public sealed record PagefileAction(bool SystemManaged) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.ca3eff0d9ef4927b");
    internal override string Identity => "pagefile";
}

/// <summary>A global TCP setting changed with "netsh int tcp set global" (autotuninglevel, rss).</summary>
public sealed record TcpGlobalAction(string Setting, string Expected) : TweakAction
{
    internal override string Target => $"TCP: {Setting}";
    internal override string Identity => $"tcp:{Setting.ToLowerInvariant()}";
}

/// <summary>
/// One key of a game's configuration file (F15). Path is already resolved for this PC. The key must exist (fail closed);
/// nothing is written while one of <see cref="LockedBy"/> is running, or when the file is read-only.
/// </summary>
/// <param name="LockedBy">Process names (without .exe) of the game that owns the file.</param>
public sealed record ConfigFileAction(string Path, ConfigFormat Format, string? Section, string Key, string Value, string[] LockedBy) : TweakAction
{
    internal override string Target => $"{WindowsPath.GetFileName(Path)}: {(Section is null ? "" : $"[{Section}] ")}{Key}";
    internal override string Identity => $"config:{Path.ToLowerInvariant()}\0{Section?.ToLowerInvariant()}\0{Key.ToLowerInvariant()}";
}

/// <summary>
/// A DWORD setting in the NVIDIA driver profile of one game (F16). If no profile lists the executable, a profile
/// "NOVAIS boost - exe" is created on apply and deleted on revert; a predefined NVIDIA profile is never deleted.
/// </summary>
public sealed record NvidiaProfileAction(string Exe, uint SettingId, string Name, uint Expected) : TweakAction
{
    internal override string Target => $"NVIDIA ({Exe}): {Name}";
    internal override string Identity => $"nvidia-app:{Exe.ToLowerInvariant()}:{SettingId:X8}";
}

/// <summary>A Radeon Software feature switched through ADLX (F16.2): AntiLag, Chill, Boost, EnhancedSync, HyprRx.</summary>
public sealed record AmdSettingAction(string Feature, bool Enabled) : TweakAction
{
    internal override string Target => $"AMD: {Feature}";
    internal override string Identity => $"amd:{Feature.ToLowerInvariant()}";
}

/// <summary>A Microsoft Defender folder exclusion (17.7). Revert removes it again; the antivirus itself is never turned off.</summary>
public sealed record DefenderExclusionAction(string Path) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.e8fad5b1349dc626", Path);
    internal override string Identity => $"defender:{Path.TrimEnd('\\').ToLowerInvariant()}";
}

/// <summary>
/// A Microsoft Store app removed for the current user only (18.1); never provisioned or system packages.
/// Revert reinstalls it from the Microsoft Store by <see cref="StoreId"/> (winget, source msstore), which needs internet.
/// </summary>
/// <param name="Name">Package name (Package.Id.Name), e.g. "Clipchamp.Clipchamp".</param>
public sealed record AppxPackageAction(string Name, string StoreId) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.4ce6472a25a08a30", Name);
    internal override string Identity => $"appx:{Name.ToLowerInvariant()}";
}

public enum SystemFeature { Hibernation, MemoryCompression }

/// <summary>A Windows feature switched on or off as a whole (18.7 hibernation, 18.9 memory compression).</summary>
public sealed record SystemFeatureAction(SystemFeature Feature, bool Enabled) : TweakAction
{
    internal override string Target => Feature switch
    {
        SystemFeature.Hibernation => "Hibernação",
        SystemFeature.MemoryCompression => global::NovaisBoost.Core.Strings.T("legacy.22f06326c10180c9"),
        _ => Feature.ToString()
    };
    internal override string Identity => $"feature:{Feature}";
}

/// <summary>
/// One "Key=Value;" entry of HKCU\Software\Microsoft\DirectX\UserGpuPreferences [DirectXUserGlobalSettings] (F19), keeping the
/// other entries (VRR, auto HDR...) that Windows stores in the same string. Value null removes the entry.
/// </summary>
public sealed record DirectXSettingAction(string Key, string? Value) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.7d5eec0b95ec40c0", Key);
    internal override string Identity => $"directx:{Key.ToLowerInvariant()}";
}

/// <summary>A device turned off or on in Device Manager (F19: unused HDMI/DisplayPort audio). Revert turns it back.</summary>
public sealed record DeviceAction(string InstanceId, string Name, bool Enabled) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.a5d4976ebc055ab7", Name);
    internal override string Identity => $"device:{InstanceId.ToLowerInvariant()}";
}

/// <summary>Use the driver's highest advertised refresh mode at the currently active display resolution.</summary>
public sealed record DisplayRefreshMaxAction : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("display.refresh_max.target");
    internal override string Identity => "display.refresh_max";
}

/// <summary>Backs up and clears known DirectX and graphics-driver shader-cache directories for the current user.</summary>
public sealed record ShaderCacheAction : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("shaderCache.target");
    internal override string Identity => "shader-cache";
}

/// <summary>A power plan owned by NOVAIS boost: created from a template on apply, deleted on revert.</summary>
public sealed record PowerPlanAction(Guid Id, string Name, Guid Template, PowerSettingValue[] Settings) : TweakAction
{
    internal override string Target => global::NovaisBoost.Core.Strings.T("legacy.50b5208f7e5435a3", Name);
    internal override string Identity => $"plan:{Id:D}";
}

public sealed record RegistryValue(RegistryValueType Kind, JsonElement Value)
{
    public static RegistryValue From<T>(RegistryValueType kind, T value) =>
        new(kind, JsonSerializer.SerializeToElement(value));

    public bool Matches(RegistryValue? other) =>
        other is not null && Kind == other.Kind && JsonElement.DeepEquals(Value, other.Value);

    internal void Validate()
    {
        var valid = Kind switch
        {
            RegistryValueType.String or RegistryValueType.ExpandString =>
                Value.ValueKind == JsonValueKind.String && !Value.GetString()!.Contains('\0'),
            RegistryValueType.Dword => Value.ValueKind == JsonValueKind.Number && Value.TryGetInt32(out _),
            RegistryValueType.Qword => Value.ValueKind == JsonValueKind.Number && Value.TryGetInt64(out _),
            RegistryValueType.MultiString => Value.ValueKind == JsonValueKind.Array &&
                Value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.String &&
                    !string.IsNullOrEmpty(item.GetString()) && !item.GetString()!.Contains('\0')),
            RegistryValueType.Binary or RegistryValueType.None => Value.ValueKind == JsonValueKind.Array &&
                Value.EnumerateArray().All(item => item.ValueKind == JsonValueKind.Number && item.TryGetByte(out _)),
            _ => false
        };
        if (!valid)
            throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.2e7a1b43747ac718", Kind));
    }
}
