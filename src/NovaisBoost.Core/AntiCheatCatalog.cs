namespace NovaisBoost.Core;

public enum SecurityFeature { SecureBoot, Tpm2, Hvci, Vbs, Iommu }

public enum SecurityRequirement { Required, Conditional, Tournament, Capable }

public sealed record AntiCheatRule(
    string GameId, string Title, string Product, string Release, DateOnly CheckedOn,
    bool Historical, bool Optional, bool ProtectProcess, IReadOnlyDictionary<SecurityFeature, SecurityRequirement> Requirements,
    IReadOnlyList<Uri> Sources)
{
    public bool NeedsReview(DateOnly today) => CheckedOn > today || CheckedOn.AddMonths(1) < today;
}

public sealed class AntiCheatCatalog
{
    private static readonly Lazy<AntiCheatCatalog> Catalog = new(() => new(DataCatalog.AntiCheatRules()));
    public static AntiCheatCatalog Embedded => Catalog.Value;

    private readonly ILookup<string, AntiCheatRule> _games;

    public AntiCheatCatalog(IEnumerable<AntiCheatRule> rules)
    {
        var rows = rules.ToArray();
        var keys = new HashSet<(string, string, string)>();
        foreach (var row in rows)
        {
            if (string.IsNullOrWhiteSpace(row.GameId) || string.IsNullOrWhiteSpace(row.Title)
                || string.IsNullOrWhiteSpace(row.Product) || string.IsNullOrWhiteSpace(row.Release)
                || row.CheckedOn == default || row.Requirements is null
                || row.Sources is not { Count: > 0 } || row.Sources.Any(url => url is not { IsAbsoluteUri: true, Scheme: "https" })
                || !keys.Add((row.GameId, row.Product, row.Release)))
                throw new InvalidDataException("Invalid or duplicate anti-cheat rule.");
        }
        _games = rows.ToLookup(row => row.GameId, StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>Returns the documented release if supplied. A missing or unrecognized release uses the current entries.</summary>
    public IReadOnlyList<AntiCheatRule> ForGame(string gameId, string? release = null)
    {
        var rows = _games[gameId];
        if (!string.IsNullOrWhiteSpace(release))
        {
            var matches = rows.Where(row => row.Release.Equals(release, StringComparison.OrdinalIgnoreCase)).ToArray();
            if (matches.Length > 0)
                return matches;
        }
        return rows.Where(row => !row.Historical).ToArray();
    }

    public bool? ProtectsProcess(string gameId)
    {
        var active = ForGame(gameId).Where(row => !row.Optional).ToArray();
        return active.Length == 0 ? null : active.Any(row => row.ProtectProcess);
    }

    public string? TweakWarning(TweakDefinition tweak, IEnumerable<InstalledGame> installed)
    {
        var results = new List<string>();
        var fallback = new List<GameDefinition>();
        foreach (var game in installed.DistinctBy(game => (game.Game.Id, game.Release)))
        {
            var rules = ForGame(game.Game.Id, game.Release);
            if (rules.Count == 0)
                fallback.Add(game.Game);
            foreach (var row in rules)
            {
                if (tweak.Id == "vbs-off" && (RequiresEnabled(row, SecurityFeature.Hvci) || RequiresEnabled(row, SecurityFeature.Vbs))
                    || tweak.Compat.AntiCheat.Any(product => row.Product.Contains(product, StringComparison.OrdinalIgnoreCase)))
                    results.Add($"{row.Title} ({row.Product})");
            }
        }

        var known = results.Count == 0 ? null : Strings.T("anticheat.tweakWarning", string.Join(", ", results.Distinct()));
        var legacy = Compatibility.AntiCheatWarning(tweak.Compat, fallback);
        return (known, legacy) switch
        {
            (null, _) => legacy,
            (_, null) => known,
            _ => known + " " + legacy
        };
    }

    private static bool RequiresEnabled(AntiCheatRule rule, SecurityFeature feature) =>
        rule.Requirements.TryGetValue(feature, out var state) && state != SecurityRequirement.Capable;
}
