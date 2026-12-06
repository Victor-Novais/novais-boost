using System.Globalization;

namespace NovaisBoost.Core;

public enum AudioEndpointRole { Render, Capture }

/// <summary>Shared-mode mix format and device processing periods reported by WASAPI for a default endpoint.</summary>
public sealed record AudioEndpointFormat(AudioEndpointRole Role, int SampleRateHz, int Channels, int ContainerBitsPerSample,
    int? ValidBitsPerSample, string FormatTag, double? DefaultPeriodMs, double? MinimumPeriodMs);

public sealed record AudioFormatReport(AudioEndpointFormat? Render, AudioEndpointFormat? Capture);

public static class AudioFormatAnalysis
{
    public static string Summary(AudioFormatReport report)
    {
        ArgumentNullException.ThrowIfNull(report);
        return string.Join("; ", Endpoint(report.Render, AudioEndpointRole.Render), Endpoint(report.Capture, AudioEndpointRole.Capture));
    }

    public static IReadOnlyList<Finding> Evaluate(AudioFormatReport? report, bool streamingSoftwareRunning)
    {
        if (!streamingSoftwareRunning || report is not { Render: { SampleRateHz: > 0 } render, Capture: { SampleRateHz: > 0 } capture } ||
            render.SampleRateHz == capture.SampleRateHz)
            return [];
        return [new Finding("audio-format-mismatch", Severity.Info, Strings.T("audio.mismatchTitle"),
            Strings.T("audio.mismatchDetail", render.SampleRateHz, capture.SampleRateHz),
            Strings.T("audio.mismatchAdvice"), "WASAPI IAudioClient::GetMixFormat")];
    }

    private static string Endpoint(AudioEndpointFormat? format, AudioEndpointRole role)
    {
        var label = Strings.T(role == AudioEndpointRole.Render ? "audio.render" : "audio.capture");
        if (format is null)
            return Strings.T("audio.unavailable", label);
        var culture = CultureInfo.GetCultureInfo(Strings.Language);
        var defaultPeriod = Period(format.DefaultPeriodMs, culture);
        var minimumPeriod = Period(format.MinimumPeriodMs, culture);
        return Strings.T("audio.endpointFormat", label, format.SampleRateHz.ToString("N0", culture), format.Channels,
            format.ContainerBitsPerSample, format.ValidBitsPerSample?.ToString(culture) ?? "—", FormatName(format.FormatTag),
            defaultPeriod, minimumPeriod);
    }

    private static string Period(double? value, CultureInfo culture) => value is { } period && double.IsFinite(period) && period >= 0
        ? period.ToString("0.00", culture) : "—";

    private static string FormatName(string tag) => tag switch
    {
        "PCM" => Strings.T("audio.format.pcm"),
        "IEEE_FLOAT" => Strings.T("audio.format.float"),
        "EXTENSIBLE" => Strings.T("audio.format.extensible"),
        _ => tag
    };
}
