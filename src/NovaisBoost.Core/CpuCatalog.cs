using System.Text.RegularExpressions;

namespace NovaisBoost.Core;

public enum CpuSegment { Desktop, Mobile }

public enum ExpectedCpuTopology { Uniform, Hybrid, CacheDomains, StackedCache, AsymmetricCache }

public sealed record CpuFamily(
    string Vendor, string Family, CpuSegment Segment, ExpectedCpuTopology ExpectedTopology,
    bool X3d, bool? IntegratedGraphics, string BiosNote, Uri Source, IReadOnlyList<string> Models);

/// <summary>Published model specifications. Affinity and power rules use the observed topology.</summary>
public sealed record CpuModelMatch(
    string Model, string Vendor, string Family, CpuSegment Segment, ExpectedCpuTopology ExpectedTopology,
    bool X3d, bool? IntegratedGraphics, string BiosNote, Uri Source)
{
    public bool Hybrid => ExpectedTopology == ExpectedCpuTopology.Hybrid;
}

public sealed partial class CpuCatalog
{
    private static readonly Lazy<CpuCatalog> Catalog = new(() => new CpuCatalog(DataCatalog.Cpus()));
    public static CpuCatalog Embedded => Catalog.Value;

    private readonly Dictionary<string, CpuModelMatch> _byName = new(StringComparer.Ordinal);
    private readonly int _maximumWords;

    public CpuCatalog(IEnumerable<CpuFamily> families)
    {
        foreach (var family in families)
        {
            if (string.IsNullOrWhiteSpace(family.Vendor) || string.IsNullOrWhiteSpace(family.Family)
                || string.IsNullOrWhiteSpace(family.BiosNote) || family.Source is not { IsAbsoluteUri: true, Scheme: "https" }
                || family.Models is not { Count: > 0 })
                throw new InvalidDataException("CPU family metadata is incomplete.");
            foreach (var model in family.Models)
            {
                var key = Normalize(model);
                if (key.Length == 0)
                    throw new InvalidDataException("CPU model is missing.");
                var match = new CpuModelMatch(model, family.Vendor, family.Family, family.Segment, family.ExpectedTopology,
                    family.X3d, family.IntegratedGraphics, family.BiosNote, family.Source);
                Add(key, match);
                // Some Windows ARM64 brand strings omit the dashes from the Qualcomm part number.
                if (family.Vendor == "Qualcomm" && key.Contains(' ', StringComparison.Ordinal))
                    Add(key.Replace(" ", "", StringComparison.Ordinal), match);
                _maximumWords = Math.Max(_maximumWords, 1 + key.Count(character => character == ' '));
            }
        }
    }

    public CpuModelMatch? Match(string? name)
    {
        if (string.IsNullOrWhiteSpace(name) || name.Length > 512)
            return null;

        var words = Normalize(name).Split(' ', StringSplitOptions.RemoveEmptyEntries);
        CpuModelMatch? found = null;
        for (var start = 0; start < words.Length; start++)
        {
            // Try the longest model first so "265K Plus" takes precedence over "265K".
            for (var count = Math.Min(_maximumWords, words.Length - start); count > 0; count--)
            {
                if (!_byName.TryGetValue(string.Join(' ', words, start, count), out var match))
                    continue;
                if (found is not null && found != match)
                    return null;
                found = match;
                start += count - 1;
                break;
            }
        }
        return found;
    }

    private void Add(string key, CpuModelMatch match)
    {
        if (!_byName.TryAdd(key, match))
            throw new InvalidDataException($"Duplicate CPU model: {match.Model}.");
    }

    private static string Normalize(string? name) =>
        Separators().Replace(BrandSuffix().Replace(name?.ToUpperInvariant() ?? "", ""), " ").Trim();

    [GeneratedRegex(@"\(R\)|\(TM\)|®|™|\bPROCESSOR\b", RegexOptions.CultureInvariant)]
    private static partial Regex BrandSuffix();

    [GeneratedRegex(@"[^A-Z0-9+]+", RegexOptions.CultureInvariant)]
    private static partial Regex Separators();
}
