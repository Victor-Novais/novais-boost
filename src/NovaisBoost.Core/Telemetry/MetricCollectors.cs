namespace NovaisBoost.Core.Telemetry;

/// <summary>
/// The code that publishes each native metric. data/metrics.json names the collector of every native metric,
/// and MetricCatalogIsComplete checks that both sides list the same IDs.
/// </summary>
public static class MetricCollectors
{
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Published { get; } = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["hardware"] = Ids("GP-01 GP-02 GP-03 GP-04 GP-05 GP-08 GP-09 GP-11 GP-12 GP-13 GP-15 GP-16 GP-19 GP-20 RM-01 RM-02 RM-05 RM-06 RM-08 RM-13 RM-14 DK-10 DK-11 DK-12 DK-15 " +
            "SY-01 SY-02 SY-03 SY-13 SY-14 SY-15 SY-17 SY-19 SY-20 SY-24 SY-25 SY-26 SY-27 NW-07 NW-08 DS-01 DS-04"),
        ["presentmon"] = Ids("FR-01 FR-02 FR-03 FR-04 FR-05 FR-06 FR-07 FR-08 FR-09 FR-10 FR-11 FR-12 FR-13 " +
            "LT-01 LT-02 LT-03 LT-04 LT-05 LT-06 GP-17 DS-03 DS-05"),
        ["etw-kernel"] = Ids("LT-09 LT-10 LT-11 LT-12 CP-17 CP-18 CP-21 CP-22"),
        ["guardian"] = Ids("SY-05 SY-06 SY-10 SY-11 RM-21"),
        ["network"] = Ids("NW-01 NW-02 NW-03 NW-04 NW-05 NW-06 NW-11"),
        ["input"] = Ids("LT-07 LT-08"),
        ["quick-bench"] = Ids("DK-05"),
        ["startup"] = Ids("SY-08"),
        ["wifi"] = Ids("NW-09"),
        ["route"] = Ids("NW-10"),
        ["wifi-scan"] = Ids("NW-12"),
        ["wasapi-audio"] = Ids("AU-01"),
        ["energy-efficiency"] = Ids("EN-01"),
        ["encoder-usage"] = Ids("ST-01"),
        ["obs-websocket"] = Ids("ST-02"),
        ["obs-capture-cost"] = Ids("ST-03"),
        ["benchmark-gain-index"] = Ids("GN-01 GN-02"),
        ["community-gain-evidence"] = Ids("GN-03"),
        ["pdh"] = Ids("CP-01 CP-15 CP-16 RM-17 RM-18 RM-20"),
        ["pdh-cpu"] = Ids("CP-02 CP-04 CP-05 CP-06 CP-07 CP-11 CP-14"),
        ["pdh-disk"] = Ids("DK-07 DK-08 DK-09 SY-12"),
        ["pdh-gpu"] = Ids("GP-18"),
        ["memory"] = Ids("RM-03 RM-04 RM-19"),
        ["quick-bench-extended"] = Ids("DK-01 DK-02 DK-03 DK-04 DK-06"),
        ["cfgmgr-storage"] = Ids("DK-13 DK-14 DK-16"),
        ["system-health"] = Ids("SY-04 SY-07 SY-09 SY-16 SY-18 SY-21 SY-22 SY-23"),
        ["dxgi"] = Ids("GP-14"),
        ["game-threads"] = Ids("CP-03"),
        ["shader-cache"] = Ids("SH-02"),
        ["event-log"] = Ids("HW-01 HW-02 HW-03"),
        ["process-activity"] = Ids("SY-28")
    };

    /// <summary>Bridge metrics are tracked separately because they improve coverage but are not native measurements.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyList<string>> Bridges { get; } = new Dictionary<string, IReadOnlyList<string>>(StringComparer.Ordinal)
    {
        ["sensor-bridge"] = Ids("CP-08 CP-09 CP-10 CP-12 CP-13 GP-06 GP-07 GP-10 RM-07 RM-09 RM-10 RM-11 RM-12 RM-15 RM-16")
    };

    /// <summary>Returns the problems that keep the catalog from matching the collectors (empty when complete).</summary>
    public static IReadOnlyList<string> Problems(MetricCatalog catalog)
    {
        var problems = new List<string>();
        var owners = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var (collector, ids) in Published)
            foreach (var id in ids)
                if (!owners.TryAdd(id, collector))
                    problems.Add($"{id} is published by {owners[id]} and {collector}.");

        foreach (var (collector, ids) in Bridges)
            foreach (var id in ids)
            {
                var metric = catalog.Find(id);
                if (metric is not { State: MetricState.Bridge } || metric.Collector != collector)
                    problems.Add($"{id} is a bridge with collector '{collector}' but the catalog says '{metric?.Collector ?? "nothing"}'.");
            }

        foreach (var metric in catalog.Entries)
        {
            var owned = owners.TryGetValue(metric.Id, out var owner);
            if (metric.State == MetricState.Declared)
            {
                if (owned)
                    problems.Add($"{metric.Id} is published by {owner} but declared in the catalog.");
                if (metric.DeclaredReason is null || string.IsNullOrWhiteSpace(metric.DeclaredReason.Portuguese) ||
                    string.IsNullOrWhiteSpace(metric.DeclaredReason.English))
                    problems.Add($"{metric.Id} is declared without a reason in both languages.");
            }
            else if (metric.State == MetricState.Native && (!owned || owner != metric.Collector))
                problems.Add($"{metric.Id} is native with collector '{metric.Collector}' but published by '{owner ?? "nothing"}'.");
            else if (metric.State == MetricState.Bridge &&
                (!Bridges.TryGetValue(metric.Collector ?? string.Empty, out var bridgeIds) || !bridgeIds.Contains(metric.Id, StringComparer.Ordinal)))
                problems.Add($"{metric.Id} is a bridge without a registered collector.");
        }

        problems.AddRange(owners.Keys.Where(id => catalog.Find(id) is null).Select(id => $"{id} is published but missing from the catalog."));
        return problems;
    }

    private static string[] Ids(string ids) => ids.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
