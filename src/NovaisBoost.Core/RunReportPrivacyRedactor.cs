using System.Net;
using System.Net.Sockets;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

/// <summary>Removes direct identifiers and network addresses from every text value in a run report.</summary>
public static partial class RunReportPrivacyRedactor
{
    private static readonly Regex PersonalPath = new(
        "(?i)(?:[a-z]:\\\\Users\\\\[^\\\\/:*?\"<>|\\r\\n]+(?:\\\\[^\\r\\n\"<>|]*)?|/(?:Users|home)/[^/\\s]+(?:/[^\\r\\n]*)?)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex UserOrMachineAssignment = new(
        "(?i)\\b(?:machine\\s*name|computer\\s*name|username|user\\s*name)\\s*[:=]\\s*(?:\"[^\"]*\"|'[^']*'|[^\\s,;|]+)",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex SerialAssignment = new(
        "(?i)\\b(?:serial(?:\\s*(?:number|no\\.?)?)?|s/n|service\\s*tag|asset\\s*tag)\\s*[:=#]\\s*[a-z0-9][a-z0-9._-]{3,}",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex MacAddress = new(
        "(?i)(?<![0-9a-f])(?:[0-9a-f]{2}[:-]){5}[0-9a-f]{2}(?![0-9a-f])|(?<![0-9a-f])(?:[0-9a-f]{4}\\.){2}[0-9a-f]{4}(?![0-9a-f])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex Ipv4Candidate = new(
        "(?<![0-9.])(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])(?:\\.(?:25[0-5]|2[0-4][0-9]|1[0-9]{2}|[1-9]?[0-9])){3}(?![0-9.])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex Ipv6Candidate = new(
        "(?i)(?<![0-9a-f:])(?:[0-9a-f]*:){2,}[0-9a-f]*(?:%[a-z0-9_.-]+)?(?![0-9a-f:])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);
    private static readonly Regex EmailAddress = new(
        "(?i)(?<![a-z0-9._%+-])[a-z0-9._%+-]+@[a-z0-9.-]+\\.[a-z]{2,}(?![a-z0-9._%+-])",
        RegexOptions.CultureInvariant | RegexOptions.Compiled);

    public static RunReport Redact(RunReport report, IEnumerable<string>? privateValues = null, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(report);
        var actualLanguage = language ?? Strings.Language;
        var replacement = Strings.In(actualLanguage, "runReport.value.redacted");
        var values = PrivateValueExpressions(privateValues);

        var node = JsonSerializer.SerializeToNode(report, RunReportJson.SerializerOptions)
            ?? throw new JsonException("Run report serialization returned no value.");
        RedactNode(node, replacement, values);
        return node.Deserialize<RunReport>(RunReportJson.SerializerOptions)
            ?? throw new JsonException("Redacted run report could not be read back.");
    }

    public static string RedactText(string value, IEnumerable<string>? privateValues = null, string? language = null)
    {
        ArgumentNullException.ThrowIfNull(value);
        var actualLanguage = language ?? Strings.Language;
        return RedactText(value, Strings.In(actualLanguage, "runReport.value.redacted"),
            PrivateValueExpressions(privateValues));
    }

    private static Regex[] PrivateValueExpressions(IEnumerable<string>? privateValues) => (privateValues ?? [])
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Distinct(StringComparer.OrdinalIgnoreCase)
        .OrderByDescending(value => value.Length)
        .Select(value => new Regex($"(?<![\\p{{L}}\\p{{N}}]){Regex.Escape(value)}(?![\\p{{L}}\\p{{N}}])",
            RegexOptions.IgnoreCase | RegexOptions.CultureInvariant | RegexOptions.Compiled))
        .ToArray();

    // The product name is public and never identifies the tester. A PC named "NOVAIS" must not turn "Plano de energia NOVAIS
    // boost" into "[removido] boost". Generated tweak names can carry device or user names, so names are still redacted.
    private const string ProductName = "NOVAIS boost";

    private static void RedactNode(JsonNode node, string replacement, IReadOnlyList<Regex> privateValues)
    {
        if (node is JsonObject obj)
        {
            foreach (var pair in obj.ToArray())
            {
                if (pair.Value is JsonValue value && value.TryGetValue<string>(out var text))
                    obj[pair.Key] = RedactText(text, replacement, privateValues);
                else if (pair.Value is not null)
                    RedactNode(pair.Value, replacement, privateValues);
            }
        }
        else if (node is JsonArray array)
        {
            for (var index = 0; index < array.Count; index++)
            {
                if (array[index] is JsonValue value && value.TryGetValue<string>(out var text))
                    array[index] = RedactText(text, replacement, privateValues);
                else if (array[index] is { } child)
                    RedactNode(child, replacement, privateValues);
            }
        }
    }

    private static string RedactText(string value, string replacement, IReadOnlyList<Regex> privateValues)
    {
        var result = PersonalPath.Replace(value, replacement);
        result = UserOrMachineAssignment.Replace(result, replacement);
        result = SerialAssignment.Replace(result, replacement);
        result = MacAddress.Replace(result, replacement);
        result = Ipv4Candidate.Replace(result, replacement);
        result = Ipv6Candidate.Replace(result, match =>
            IPAddress.TryParse(match.Value, out var address) && address.AddressFamily == AddressFamily.InterNetworkV6
                ? replacement : match.Value);
        result = EmailAddress.Replace(result, replacement);
        foreach (var privateValue in privateValues)
        {
            var input = result;
            result = privateValue.Replace(input, match => InsideProductName(input, match) ? match.Value : replacement);
        }
        return result;
    }

    private static bool InsideProductName(string text, Match match)
    {
        for (var start = text.IndexOf(ProductName, StringComparison.OrdinalIgnoreCase); start >= 0;
             start = text.IndexOf(ProductName, start + 1, StringComparison.OrdinalIgnoreCase))
        {
            if (match.Index >= start && match.Index + match.Length <= start + ProductName.Length)
                return true;
        }
        return false;
    }
}
