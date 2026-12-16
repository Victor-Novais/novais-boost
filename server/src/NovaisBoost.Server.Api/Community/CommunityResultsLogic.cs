using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using NovaisBoost.Core;

namespace NovaisBoost.Server.Api.Community;

public static class CommunityResultsLogic
{
    private const int MaximumBatchSize = 100;
    private const int MinimumProvenSamples = 30;
    private static readonly HashSet<string> AllowedFields = new(StringComparer.Ordinal)
    {
        "cpu", "gpu", "ramGb", "ramMts", "windowsBuild", "month", "tweaks", "group", "game", "verdict",
        "averageFpsChange", "onePercentLowChange", "ciLowPercent", "ciHighPercent", "appVersion"
    };

    public static bool TryParseBatch(JsonElement body, out IReadOnlyList<CommunityResultRow> rows)
    {
        rows = [];
        if (body.ValueKind != JsonValueKind.Array || body.GetArrayLength() is < 1 or > MaximumBatchSize)
        {
            return false;
        }

        var parsed = new List<CommunityResultRow>();
        foreach (var item in body.EnumerateArray())
        {
            if (!TryParseResult(item, out var result))
            {
                return false;
            }

            foreach (var tweak in result.Tweaks.Distinct(StringComparer.Ordinal))
            {
                parsed.Add(new CommunityResultRow(
                    result.Cpu,
                    result.Gpu,
                    result.RamGb,
                    result.RamMts,
                    result.WindowsBuild,
                    result.Month,
                    tweak,
                    result.Group,
                    result.Game,
                    result.Verdict,
                    result.AverageFpsChange,
                    result.OnePercentLowChange,
                    result.CiLowPercent,
                    result.CiHighPercent,
                    result.AppVersion));
            }
        }

        rows = parsed;
        return true;
    }

    public static IReadOnlyList<CommunityEvidence> Aggregate(IEnumerable<CommunityAggregateSample> samples)
    {
        var result = new List<CommunityEvidence>();
        foreach (var group in samples.GroupBy(sample => sample.Tweak, StringComparer.Ordinal))
        {
            var values = group.Select(sample => sample.Change).ToArray();
            if (values.Length < 3)
            {
                continue;
            }

            var mean = values.Average();
            var variance = values.Sum(value => (value - mean) * (value - mean)) / (values.Length - 1);
            var margin = 1.96 * Math.Sqrt(variance / values.Length);
            result.Add(new CommunityEvidence(
                group.Key,
                values.Length,
                RoundLikeJavaScript(mean),
                RoundLikeJavaScript(mean - margin),
                RoundLikeJavaScript(mean + margin),
                group.Count(sample => string.Equals(sample.Verdict, "Worse", StringComparison.Ordinal))));
        }

        return result.OrderBy(item => item.Tweak, StringComparer.Ordinal).ToArray();
    }

    public static IReadOnlyList<CommunitySummaryResponse> Summarize(IEnumerable<CommunityAggregateSample> samples) =>
        samples
            .GroupBy(sample => HardwareClass(sample.Cpu, sample.Gpu), StringComparer.Ordinal)
            .Select(group => new CommunitySummaryResponse(
                group.Key,
                group.Count(),
                Aggregate(group).Select(item => new CommunitySummaryEvidence(
                    item.Tweak,
                    item.Samples,
                    item.OnePercentLowChange,
                    item.CiLowPercent,
                    item.CiHighPercent,
                    item.Worse,
                    item.Samples >= MinimumProvenSamples && item.CiLowPercent > 0 && item.Worse == 0)).ToArray()))
            .Where(summary => summary.Tweaks.Count > 0)
            .OrderBy(summary => summary.HardwareClass, StringComparer.Ordinal)
            .ToArray();

    public static string HardwareClass(string? cpu, string? gpu) =>
        $"{Vendor(cpu, [("Intel", "intel|core|xeon|pentium|celeron"), ("AMD", "amd|ryzen|athlon|epyc"), ("Qualcomm", "qualcomm|snapdragon")])} CPU + " +
        $"{Vendor(gpu, [("NVIDIA", "nvidia|geforce|rtx|gtx"), ("AMD", "amd|radeon|rx\\s?\\d"), ("Intel", "intel|arc|iris|uhd")])} GPU";

    private static string Vendor(string? value, (string Vendor, string Pattern)[] vendors)
    {
        if (!string.IsNullOrWhiteSpace(value))
        {
            foreach (var vendor in vendors)
            {
                if (Regex.IsMatch(value, vendor.Pattern, RegexOptions.IgnoreCase | RegexOptions.CultureInvariant))
                {
                    return vendor.Vendor;
                }
            }
        }

        return "Outro";
    }

    private static bool TryParseResult(JsonElement item, out CommunityResult result)
    {
        result = null!;
        if (item.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var properties = item.EnumerateObject().ToArray();
        if (properties.Length != AllowedFields.Count || properties.Any(property => !AllowedFields.Contains(property.Name)) ||
            properties.Select(property => property.Name).Distinct(StringComparer.Ordinal).Count() != AllowedFields.Count)
        {
            return false;
        }

        if (!TryGetText(item, "cpu", IsModelText, out var cpu) ||
            !TryGetText(item, "gpu", IsModelText, out var gpu) ||
            !TryGetInteger(item, "ramGb", 0, 2_048, out var ramGb) ||
            !TryGetInteger(item, "ramMts", 0, 20_000, out var ramMts) ||
            !TryGetString(item, "windowsBuild", out var windowsBuild) || !IsDigits(windowsBuild, 5) ||
            !TryGetString(item, "month", out var month) || !IsMonthShape(month) ||
            !TryGetStringArray(item, "tweaks", out var tweaks) || tweaks.Count is < 1 or > 40 ||
            tweaks.Any(tweak => tweak.Length > 60 || !IsTweakId(tweak)) ||
            !TryGetText(item, "group", IsModelText, out var group) ||
            !TryGetText(item, "game", IsModelText, out var game) ||
            !TryGetString(item, "verdict", out var verdict) || verdict is not ("RealGain" or "WithinNoise" or "Worse") ||
            !TryGetNumber(item, "averageFpsChange", -90, 300, out var averageFpsChange) ||
            !TryGetNumber(item, "onePercentLowChange", -90, 300, out var onePercentLowChange) ||
            !TryGetNumber(item, "ciLowPercent", -90, 300, out var ciLowPercent) ||
            !TryGetNumber(item, "ciHighPercent", -90, 300, out var ciHighPercent) ||
            ciLowPercent > ciHighPercent ||
            !TryGetString(item, "appVersion", out var appVersion) || !IsAppVersion(appVersion))
        {
            return false;
        }

        result = new CommunityResult(
            cpu, gpu, ramGb, ramMts, windowsBuild, month, tweaks.ToArray(), group, game, verdict,
            averageFpsChange, onePercentLowChange, ciLowPercent, ciHighPercent, appVersion);
        return true;
    }

    private static bool TryGetText(JsonElement item, string propertyName, Func<string, bool> validator, out string value)
    {
        value = string.Empty;
        return TryGetString(item, propertyName, out value) && validator(value);
    }

    private static bool TryGetString(JsonElement item, string propertyName, out string value)
    {
        value = string.Empty;
        if (!item.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.String)
        {
            return false;
        }

        value = property.GetString() ?? string.Empty;
        return true;
    }

    private static bool TryGetStringArray(JsonElement item, string propertyName, out List<string> values)
    {
        values = [];
        if (!item.TryGetProperty(propertyName, out var property) || property.ValueKind != JsonValueKind.Array)
        {
            return false;
        }

        foreach (var value in property.EnumerateArray())
        {
            if (value.ValueKind != JsonValueKind.String)
            {
                return false;
            }

            values.Add(value.GetString() ?? string.Empty);
        }

        return true;
    }

    private static bool TryGetInteger(JsonElement item, string propertyName, int minimum, int maximum, out int value)
    {
        value = 0;
        return item.TryGetProperty(propertyName, out var property) && property.TryGetInt32(out value) &&
            value >= minimum && value <= maximum;
    }

    private static bool TryGetNumber(JsonElement item, string propertyName, double minimum, double maximum, out double value)
    {
        value = 0;
        return item.TryGetProperty(propertyName, out var property) && property.TryGetDouble(out value) &&
            double.IsFinite(value) && value >= minimum && value <= maximum;
    }

    private static bool IsModelText(string value)
    {
        var length = 0;
        foreach (var rune in value.EnumerateRunes())
        {
            length++;
            if (length > 60)
            {
                return false;
            }

            if (!Rune.IsLetterOrDigit(rune) && rune.Value is not (' ' or '.' or ',' or '(' or ')' or '+' or '-' or '_' or '/'))
            {
                return false;
            }
        }

        return length > 0;
    }

    private static bool IsTweakId(string value)
    {
        if (value.Length == 0 || value[0] == '-' || value[^1] == '-')
        {
            return false;
        }

        var previousWasDash = false;
        foreach (var character in value)
        {
            if (character == '-')
            {
                if (previousWasDash)
                {
                    return false;
                }

                previousWasDash = true;
                continue;
            }

            if (!char.IsAsciiLetterLower(character) && !char.IsAsciiDigit(character))
            {
                return false;
            }

            previousWasDash = false;
        }

        return true;
    }

    private static bool IsDigits(string value, int length) =>
        value.Length == length && value.All(char.IsAsciiDigit);

    private static bool IsMonthShape(string value) =>
        value.Length == 7 && value[4] == '-' && IsDigits(value[..4], 4) && IsDigits(value[5..], 2);

    private static bool IsAppVersion(string value) =>
        value.Length is >= 1 and <= 20 && value.All(character =>
            char.IsAsciiLetterOrDigit(character) || character is '_' or '.' or '-');

    private static double RoundLikeJavaScript(double value) => Math.Floor(value * 100d + 0.5d) / 100d;
}

public sealed record CommunitySummaryResponse(
    [property: JsonPropertyName("class")] string HardwareClass,
    int Results,
    IReadOnlyList<CommunitySummaryEvidence> Tweaks);

public sealed record CommunitySummaryEvidence(
    string Tweak,
    int Samples,
    double OnePercentLowChange,
    double CiLowPercent,
    double CiHighPercent,
    int Worse,
    bool Proven);
