using System.Globalization;
using System.Text.Json.Serialization;

namespace NovaisBoost.Core;

public interface IRegistry
{
    RegistryState Read(RegistryAction action);
    void Write(RegistryAction action, RegistryState state);
}

public interface IServiceController
{
    /// <summary>Returns null when the service is not installed.</summary>
    ServiceStartup? GetStartup(string name);
    void SetStartup(string name, ServiceStartup startup);
}

public interface IScheduledTasks
{
    TaskState Get(string path);
    void SetEnabled(string path, bool enabled);
}

public interface INvidiaSettings
{
    NvidiaSettingState Read(uint settingId);
    void Write(uint settingId, NvidiaSettingState state);
}

public interface IDnsSettings
{
    DnsState Read(DnsAction action);
    void Write(DnsAction action, DnsState state);
}

/// <summary>Boot configuration of the running Windows ({current}). Values come back canonical ("yes"/"no" for booleans).</summary>
public interface IBcdStore
{
    BcdState Read(string element);
    void Write(string element, BcdState state);
}

public interface IPagefile
{
    PagefileState Read();
    void Write(PagefileState state);
}

/// <summary>Global TCP settings (netsh int tcp ... global).</summary>
public interface ITcpSettings
{
    TcpState Read(string setting);
    void Write(string setting, TcpState state);
}

/// <summary>Game configuration files. The real implementation adds file IO, the read-only check and the process check.</summary>
public interface IConfigFiles
{
    ConfigFileState Read(ConfigFileAction action);
    void Write(ConfigFileAction action, ConfigFileState state);

    /// <summary>True while the game that owns the file is running (it would overwrite the change when it closes).</summary>
    bool IsInUse(ConfigFileAction action);
}

/// <summary>Per-application NVIDIA driver profiles (DRS).</summary>
public interface INvidiaProfiles
{
    NvidiaProfileState Read(string exe, uint settingId);
    void Write(string exe, uint settingId, NvidiaProfileState state);
}

/// <summary>Radeon Software settings through ADLX. IsAvailable is false when the driver or the integration is missing.</summary>
public interface IAmdSettings
{
    bool IsAvailable { get; }
    AmdSettingState Read(string feature);
    void Write(string feature, AmdSettingState state);
}

/// <summary>Microsoft Defender folder exclusions (MSFT_MpPreference).</summary>
public interface IDefenderExclusions
{
    bool Contains(string path);
    void Set(string path, bool excluded);
}

/// <summary>Microsoft Store apps of the current user (18.1).</summary>
public interface IAppxPackages
{
    bool IsInstalled(string name);
    void Remove(string name);

    /// <summary>Reinstalls from the Microsoft Store. Throws with a clear message when it fails (e.g. no internet).</summary>
    void Install(string name, string storeId);
}

/// <summary>Whole-Windows features (hibernation, memory compression). IsEnabled is null when the feature is not available.</summary>
public interface ISystemFeatures
{
    bool? IsEnabled(SystemFeature feature);
    void Set(SystemFeature feature, bool enabled);
}

/// <summary>Entries of DirectXUserGlobalSettings (see <see cref="DirectXSettings"/>).</summary>
public interface IDirectXSettings
{
    string? Read(string key);
    void Write(string key, string? value);
}

/// <summary>Devices by PnP instance id. IsEnabled is null when the device is not present.</summary>
public interface IDevices
{
    bool? IsEnabled(string instanceId);
    void SetEnabled(string instanceId, bool enabled);
}

/// <summary>Display mode access. Applying the refresh action must keep an automatic rollback armed until the user confirms.</summary>
public interface IDisplayModeSettings
{
    DisplayModeState ReadCurrent(DisplayRefreshMaxAction action);
    DisplayModeState ReadMaximum(DisplayRefreshMaxAction action);
    bool ApplyWithRollback(DisplayModeState previous, DisplayModeState target, TimeSpan confirmationWindow);
    void Write(DisplayModeState mode);
}

public interface IShaderCaches
{
    ShaderCacheState Read(ShaderCacheAction action);
    void Write(ShaderCacheAction action, ShaderCacheState state);
}

public interface IPowerPlans
{
    PowerPlanState Read(PowerPlanAction plan);
    void Write(PowerPlanAction plan, PowerPlanState state);
}

public interface IPowerConfig
{
    Guid GetActiveScheme();
    void SetActiveScheme(Guid scheme);
}

public interface IRestorePointProvider
{
    RestorePoint Ensure();
}

public sealed record RestorePoint(long SequenceNumber, bool Reused);

public sealed class SystemProtectionDisabledException()
    : InvalidOperationException(global::NovaisBoost.Core.Strings.T("legacy.836a54c4c5d0c08f"));

public interface IActionLog
{
    void Info(string message);
    void Warning(string message);
    void Error(string message);
}

[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]
[JsonDerivedType(typeof(RegistryState), "registry")]
[JsonDerivedType(typeof(ServiceState), "service")]
[JsonDerivedType(typeof(PowerState), "powercfg")]
[JsonDerivedType(typeof(TaskState), "scheduledTask")]
[JsonDerivedType(typeof(PowerPlanState), "powerPlan")]
[JsonDerivedType(typeof(NvidiaSettingState), "nvidiaSetting")]
[JsonDerivedType(typeof(DnsState), "dns")]
[JsonDerivedType(typeof(BcdState), "bcd")]
[JsonDerivedType(typeof(PagefileState), "pagefile")]
[JsonDerivedType(typeof(TcpState), "tcpGlobal")]
[JsonDerivedType(typeof(ConfigFileState), "configFile")]
[JsonDerivedType(typeof(NvidiaProfileState), "nvidiaProfile")]
[JsonDerivedType(typeof(AmdSettingState), "amdSetting")]
[JsonDerivedType(typeof(DefenderExclusionState), "defenderExclusion")]
[JsonDerivedType(typeof(AppxPackageState), "appxPackage")]
[JsonDerivedType(typeof(SystemFeatureState), "systemFeature")]
[JsonDerivedType(typeof(DirectXSettingState), "directxSetting")]
[JsonDerivedType(typeof(DeviceState), "device")]
[JsonDerivedType(typeof(DisplayModeState), "displayMode")]
[JsonDerivedType(typeof(ShaderCacheState), "shaderCache")]
public abstract record SettingState
{
    internal virtual bool Matches(SettingState other) => Equals(other);
    internal abstract string Display { get; }
}

public sealed record NativeRegistryValue(uint Type, byte[] Data);

/// <param name="MissingSegments">When the key is absent: how many trailing path segments did not exist,
/// so a revert removes exactly the keys that were created.</param>
public sealed record RegistryState(bool KeyExists, RegistryValue? Value, NativeRegistryValue? Native = null, int MissingSegments = 0) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is RegistryState registry && KeyExists == registry.KeyExists &&
        (registry.Native is null || Native is not null &&
            Native.Type == registry.Native.Type && Native.Data.AsSpan().SequenceEqual(registry.Native.Data)) &&
        (Value is null ? registry.Value is null : Value.Matches(registry.Value));

    // "Key absent" and "value absent" read the same to the user, and a key created by an earlier
    // tweak in the same batch must not invalidate the reviewed preview of the next one.
    internal override string Display => Value is not null ? $"{Value.Kind} {Value.Value.GetRawText()}" : global::NovaisBoost.Core.Strings.T("legacy.bfac082e10e7d336");
}

public sealed record ServiceState(ServiceStartup? Startup) : SettingState
{
    internal override string Display => Startup switch
    {
        null => global::NovaisBoost.Core.Strings.T("legacy.592b04a21bea6c77"),
        ServiceStartup.Automatic => "automático",
        ServiceStartup.AutomaticDelayed => global::NovaisBoost.Core.Strings.T("legacy.86dfa96738056275"),
        ServiceStartup.Manual => "manual",
        ServiceStartup.Disabled => "desativado",
        _ => throw new InvalidDataException(global::NovaisBoost.Core.Strings.T("legacy.b7399f784154fc4e"))
    };
}

public sealed record PowerState(Guid Scheme) : SettingState
{
    internal override string Display => Scheme.ToString("D");
}

public sealed record TaskState(bool Exists, bool Enabled) : SettingState
{
    internal override string Display => !Exists ? global::NovaisBoost.Core.Strings.T("legacy.448594465fd3d2d9") : Enabled ? "ativada" : "desativada";
}

/// <param name="Defined">False when the global profile uses the driver default (no explicit value).</param>
public sealed record NvidiaSettingState(bool Defined, uint Value) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is NvidiaSettingState nvidia && Defined == nvidia.Defined && (!Defined || Value == nvidia.Value);

    internal override string Display => Defined ? $"0x{Value:X}" : global::NovaisBoost.Core.Strings.T("legacy.249a65946b682587");
}

public sealed record DnsState(string[] Servers) : SettingState
{
    internal override bool Matches(SettingState other) => other is DnsState dns && Servers.SequenceEqual(dns.Servers);
    internal override string Display => Servers.Length == 0 ? global::NovaisBoost.Core.Strings.T("legacy.c25be07e3b379897") : string.Join(", ", Servers);
}

/// <param name="Value">Null when the element is not set (Windows default).</param>
public sealed record BcdState(string? Value) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is BcdState bcd && string.Equals(Value, bcd.Value, StringComparison.OrdinalIgnoreCase);
    internal override string Display => Value ?? global::NovaisBoost.Core.Strings.T("legacy.839641207dc18414");
}

/// <summary>One manual paging file (sizes in MB; 0 and 0 = size managed by the system on that drive).</summary>
public sealed record PagefileSetting(string Path, uint InitialMb, uint MaximumMb);

/// <param name="Files">Manual paging files. Ignored when SystemManaged is true.</param>
public sealed record PagefileState(bool SystemManaged, PagefileSetting[] Files) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is PagefileState pagefile && SystemManaged == pagefile.SystemManaged &&
        (SystemManaged || Files.OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase)
            .SequenceEqual(pagefile.Files.OrderBy(file => file.Path, StringComparer.OrdinalIgnoreCase)));

    internal override string Display => SystemManaged ? "gerenciado pelo sistema"
        : Files.Length == 0 ? global::NovaisBoost.Core.Strings.T("legacy.b9ad14a294d4a3eb")
        : string.Join(", ", Files.Select(file => file.InitialMb == 0 && file.MaximumMb == 0 ? global::NovaisBoost.Core.Strings.T("legacy.588beca14fc029cc", file.Path)
            : $"{file.Path} ({file.InitialMb}-{file.MaximumMb} MB)"));
}

/// <param name="Value">Current value of the key; null when the key is missing.</param>
/// <param name="Original">The whole file (base64) as it was read; kept in the backup so revert can restore it byte for byte.</param>
public sealed record ConfigFileState(bool FileExists, string? Value, string? Original = null) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is ConfigFileState config && FileExists == config.FileExists && string.Equals(Value, config.Value, StringComparison.Ordinal);
    internal override string Display => !FileExists ? global::NovaisBoost.Core.Strings.T("legacy.02b2f806816de881") : Value ?? "chave ausente";
}

/// <param name="AppKnown">Some profile lists the executable (predefined by NVIDIA or created before).</param>
/// <param name="Defined">The setting is set in that profile (otherwise the profile/driver default applies).</param>
public sealed record NvidiaProfileState(bool AppKnown, bool Defined, uint Value) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is NvidiaProfileState state && AppKnown == state.AppKnown && Defined == state.Defined && (!Defined || Value == state.Value);
    internal override string Display => !AppKnown ? global::NovaisBoost.Core.Strings.T("legacy.990acb93a906a31e") : Defined ? $"0x{Value:X}" : global::NovaisBoost.Core.Strings.T("legacy.5d7e1aa7969bcba5");
}

public sealed record AmdSettingState(bool Enabled) : SettingState
{
    internal override string Display => Enabled ? "ligado" : "desligado";
}

public sealed record DefenderExclusionState(bool Excluded) : SettingState
{
    internal override string Display => Excluded ? global::NovaisBoost.Core.Strings.T("legacy.834be6709e6a5910") : "verificada normalmente";
}

public sealed record AppxPackageState(bool Installed) : SettingState
{
    internal override string Display => Installed ? "instalado" : "removido";
}

/// <param name="Enabled">Null when the feature is not available on this PC.</param>
public sealed record SystemFeatureState(bool? Enabled) : SettingState
{
    internal override string Display => Enabled switch { true => "ligado", false => "desligado", null => "indisponível" };
}

public sealed record DirectXSettingState(string? Value) : SettingState
{
    internal override string Display => Value ?? global::NovaisBoost.Core.Strings.T("legacy.10cdf8c45fd88909");
}

/// <param name="Enabled">Null when the device is not present.</param>
public sealed record DeviceState(bool? Enabled) : SettingState
{
    internal override string Display => Enabled switch { true => "ativado", false => "desativado", null => global::NovaisBoost.Core.Strings.T("legacy.c50bfe51757c9632") };
}

public sealed record DisplayModeState(string DeviceName, int Width, int Height, int RefreshRate) : SettingState
{
    internal override bool Matches(SettingState other) => other is DisplayModeState mode &&
        string.Equals(DeviceName, mode.DeviceName, StringComparison.OrdinalIgnoreCase) &&
        Width == mode.Width && Height == mode.Height && RefreshRate == mode.RefreshRate;

    internal override string Display => Strings.T("display.refresh_max.mode", Width, Height, RefreshRate);
}

public sealed record ShaderCacheDirectoryState(string Path, int Files, long Bytes, DateTime OldestFileUtc, DateTime NewestFileUtc);

/// <param name="BackupPresent">True when the cache contents are in the reversible backup directory.</param>
public sealed record ShaderCacheState(ShaderCacheDirectoryState[] Directories, bool BackupPresent) : SettingState
{
    internal override bool Matches(SettingState other)
    {
        if (other is not ShaderCacheState state || BackupPresent != state.BackupPresent)
            return false;
        if (BackupPresent)
            return true;
        return Directories.OrderBy(directory => directory.Path, StringComparer.OrdinalIgnoreCase)
            .SequenceEqual(state.Directories.OrderBy(directory => directory.Path, StringComparer.OrdinalIgnoreCase));
    }

    internal override string Display
    {
        get
        {
            if (BackupPresent)
                return global::NovaisBoost.Core.Strings.T("shaderCache.backupPresent", Directories.Length,
                    Directories.Sum(directory => directory.Files), Directories.Sum(directory => directory.Bytes));
            if (Directories.Length == 0)
                return global::NovaisBoost.Core.Strings.T("shaderCache.empty");

            var oldest = Directories.Where(directory => directory.Files > 0)
                .Select(directory => directory.OldestFileUtc).DefaultIfEmpty(DateTime.MinValue).Min();
            var age = oldest == DateTime.MinValue
                ? global::NovaisBoost.Core.Strings.T("shaderCache.ageUnknown")
                : oldest.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture);
            return global::NovaisBoost.Core.Strings.T("shaderCache.summary", Directories.Length,
                Directories.Sum(directory => directory.Files), Directories.Sum(directory => directory.Bytes), age);
        }
    }
}

public sealed record TcpState(string Value) : SettingState
{
    internal override bool Matches(SettingState other) => other is TcpState tcp && string.Equals(Value, tcp.Value, StringComparison.OrdinalIgnoreCase);
    internal override string Display => Value;
}

public sealed record PowerPlanState(bool Exists, PowerSettingValue[]? Settings) : SettingState
{
    internal override bool Matches(SettingState other) =>
        other is PowerPlanState plan && Exists == plan.Exists && (!Exists || (Settings ?? []).SequenceEqual(plan.Settings ?? []));

    internal override string Display => !Exists ? "ausente" : global::NovaisBoost.Core.Strings.T("legacy.5f0f17778d63f173", Settings?.Length ?? 0);
}
