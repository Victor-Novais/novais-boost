using NovaisBoost.Core;
using NovaisBoost.App.Telemetry;

namespace NovaisBoost.App;

/// <summary>Radeon settings through the injected, versioned ADLX boundary.</summary>
internal sealed class AmdAdlx(IAdlxApi? api = null) : IAmdSettings
{
    private readonly IAdlxApi _api = api ?? new NativeAdlxApi();

    public static bool DriverHasAdlx => NativeAdlxApi.DriverDllPresent;
    public bool IsAvailable => _api.IsAvailable;

    public AmdSettingState Read(string feature) => _api.ReadSetting(feature);

    public void Write(string feature, AmdSettingState state) => _api.WriteSetting(feature, state);
}
