using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NovaisBoost.Core.Telemetry;

namespace NovaisBoost.Core;

/// <param name="Enabled">Opt-in (off by default): send A/B results and read what other PCs measured.</param>
/// <param name="Prompted">The consent screen was already shown once.</param>
/// <param name="Endpoint">Base address of the service (POST /v1/results, GET /v1/evidence).</param>
public sealed record CommunitySettings(bool Enabled = false, bool Prompted = false, string? Endpoint = null);

/// <summary>
/// What one A/B test sends (F21). Hardware models, the Windows build, the tested tweaks and the relative result only:
/// never a name, e-mail, serial number, IP, machine name or the list of programs. The date is the month only.
/// </summary>
public sealed record CommunityResult(string Cpu, string Gpu, int RamGb, int RamMts, string WindowsBuild, string Month,
    string[] Tweaks, string Group, string Game, string Verdict, double AverageFpsChange, double OnePercentLowChange,
    double CiLowPercent, double CiHighPercent, string AppVersion);

/// <summary>Aggregate for one tweak on one hardware class, as returned by GET /v1/evidence.</summary>
/// <param name="Worse">How many of the results came out worse (verdict "Worse"). Absent in older answers, which count as zero.</param>
public sealed record CommunityEvidence(string Tweak, int Samples, double OnePercentLowChange, double CiLowPercent, double CiHighPercent, int Worse = 0);

public sealed record CommunityClassSummary(
    [property: JsonPropertyName("class")] string HardwareClass,
    int Results,
    IReadOnlyList<CommunityEvidence> Tweaks);

public sealed record CommunityGainEstimate(string HardwareClass, string Tweak, int Samples,
    double OnePercentLowChange, double CiLowPercent, double CiHighPercent);

public static partial class Community
{
    /// <summary>A tweak becomes "measured" for a hardware class with at least this many results...</summary>
    public const int MinSamples = 30;

    public static CommunityResult Build(HardwareSnapshot pc, IReadOnlyList<LocalEvidenceEntry> entries, string appVersion)
    {
        var first = entries.Count > 0 ? entries[0] : throw new ArgumentException(global::NovaisBoost.Core.Strings.T("legacy.4d492f74ccf59235"), nameof(entries));
        var gpu = pc.Gpus.FirstOrDefault(item => item.IsDiscrete) ?? (pc.Gpus.Count > 0 ? pc.Gpus[0] : null);
        var modules = pc.Memory?.Modules ?? [];
        return new CommunityResult(Model(pc.Cpu?.Name), Model(gpu?.Name),
            pc.Memory is { } memory ? (int)Math.Round(memory.TotalBytes / 1_073_741_824d) : 0,
            modules.Count == 0 ? 0 : modules.Max(module => module.ConfiguredMts),
            pc.Os.Build, first.MeasuredAt.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            entries.Select(entry => entry.TweakId).Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray(),
            first.Group, first.Game, first.Verdict.ToString(),
            Math.Round(first.AverageFpsChange, 2), Math.Round(first.OnePercentLowChange, 2),
            Math.Round(first.CiLowPercent, 2), Math.Round(first.CiHighPercent, 2), appVersion);
    }

    /// <summary>"AMD Ryzen 5 7600X 6-Core Processor" → "AMD Ryzen 5 7600X"; trademarks and core counts removed.</summary>
    public static string Model(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "desconhecido";
        var clean = Trademarks().Replace(name, "");
        clean = CoreCount().Replace(clean, "");
        clean = Frequency().Replace(clean, "");
        clean = Regex.Replace(clean, @"\s+", " ").Trim();
        return clean.Length > 60 ? clean[..60] : clean;
    }

    public static string ToJson(CommunityResult result) => JsonSerializer.Serialize(result, TweakCatalog.JsonOptions);

    public static IReadOnlyList<CommunityEvidence> ParseEvidence(string json) =>
        JsonSerializer.Deserialize<CommunityEvidence[]>(json, TweakCatalog.JsonOptions) ?? [];

    public static IReadOnlyList<CommunityClassSummary> ParseClassSummaries(string json) =>
        JsonSerializer.Deserialize<CommunityClassSummary[]>(json, TweakCatalog.JsonOptions) ?? [];

    public static string HardwareClass(string? cpu, string? gpu) =>
        $"{Vendor(cpu, [("Intel", "intel|core|xeon|pentium|celeron"), ("AMD", "amd|ryzen|athlon|epyc"), ("Qualcomm", "qualcomm|snapdragon")])} CPU + " +
        $"{Vendor(gpu, [("NVIDIA", "nvidia|geforce|rtx|gtx"), ("AMD", "amd|radeon|rx\\s?\\d"), ("Intel", "intel|arc|iris|uhd")])} GPU";

    public static CommunityGainEstimate? ExpectedGain(IEnumerable<CommunityClassSummary> summaries,
        string? cpu, string? gpu, string tweakId)
    {
        var expectedHardwareClass = HardwareClass(cpu, gpu);
        var classes = summaries.Where(summary => string.Equals(summary.HardwareClass, expectedHardwareClass,
            StringComparison.OrdinalIgnoreCase)).ToArray();
        if (classes.Length != 1 || classes[0].Tweaks is null)
            return null;
        var matches = classes[0].Tweaks.Where(item => string.Equals(item.Tweak, tweakId, StringComparison.Ordinal)).ToArray();
        if (matches.Length != 1)
            return null;
        var evidence = matches[0];
        if (evidence.Samples < MinSamples || !double.IsFinite(evidence.OnePercentLowChange) ||
            !double.IsFinite(evidence.CiLowPercent) || !double.IsFinite(evidence.CiHighPercent) ||
            evidence.CiLowPercent <= 0 || evidence.CiHighPercent < evidence.CiLowPercent)
            return null;
        return new(classes[0].HardwareClass, evidence.Tweak, evidence.Samples, evidence.OnePercentLowChange,
            evidence.CiLowPercent, evidence.CiHighPercent);
    }

    public static IReadOnlyList<CommunityGainEstimate> ExpectedGains(IEnumerable<CommunityClassSummary> summaries,
        string? cpu, string? gpu)
    {
        var materialized = summaries.ToArray();
        var expectedClass = HardwareClass(cpu, gpu);
        var matchingClasses = materialized.Where(summary => string.Equals(summary.HardwareClass, expectedClass,
            StringComparison.OrdinalIgnoreCase)).ToArray();
        if (matchingClasses.Length != 1 || matchingClasses[0].Tweaks is null)
            return [];
        return matchingClasses[0].Tweaks.Select(item => ExpectedGain(materialized, cpu, gpu, item.Tweak))
            .OfType<CommunityGainEstimate>().ToArray();
    }

    public static MetricSample? ExpectedGainSample(CommunityGainEstimate? estimate, DateTimeOffset timestamp) => estimate is null
        ? null
        : new("GN-03", timestamp, estimate.OnePercentLowChange,
            "Anonymous community 1% low evidence for a coarse CPU/GPU vendor class; N >= 30 and 95% CI lower bound > 0",
            MetricQuality.Estimated, "community-gain-evidence", DescribeExpectedGain(estimate));

    public static string DescribeExpectedGain(CommunityGainEstimate estimate) =>
        Strings.T("community.gainEstimate", estimate.HardwareClass, estimate.OnePercentLowChange,
            estimate.Tweak, estimate.Samples, estimate.CiLowPercent, estimate.CiHighPercent);

    /// <summary>...a 95% interval of the 1% low change entirely above zero, and no result that came out worse (F32.8).</summary>
    public static bool IsProven(CommunityEvidence evidence) => evidence.Samples >= MinSamples && evidence.CiLowPercent > 0 && evidence.Worse == 0;

    public static bool IsProvenWorse(CommunityEvidence evidence) => evidence.Samples >= MinSamples && evidence.CiHighPercent < 0;

    /// <summary>Community sample count only; this is not a result measured on this PC.</summary>
    public static string Describe(CommunityEvidence evidence) =>
        Strings.T("community.evidenceSummary", evidence.Samples);

    private static string Vendor(string? name, (string Vendor, string Pattern)[] vendors)
    {
        if (string.IsNullOrWhiteSpace(name))
            return "Outro";
        return vendors.FirstOrDefault(candidate => Regex.IsMatch(name, candidate.Pattern, RegexOptions.IgnoreCase)).Vendor ?? "Outro";
    }

    [GeneratedRegex(@"\((R|TM|tm|r)\)|®|™|\bCPU\b|\bProcessor\b|\bwith Radeon Graphics\b", RegexOptions.IgnoreCase)]
    private static partial Regex Trademarks();

    [GeneratedRegex(@"\b\d+-Core\b", RegexOptions.IgnoreCase)]
    private static partial Regex CoreCount();

    [GeneratedRegex(@"@\s*[\d.]+\s*GHz", RegexOptions.IgnoreCase)]
    private static partial Regex Frequency();
}
