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
            "SY-01 SY-02 SY-03 SY-13 SY-14 SY-15 SY-17 SY-19 SY-20 SY-24 NW-07 NW-08"),
        ["presentmon"] = Ids("FR-01 FR-02 FR-03 FR-04 FR-05 FR-06 FR-07 FR-08 FR-09 FR-10 FR-11 FR-12 FR-13 " +
            "LT-01 LT-02 LT-03 LT-04 LT-05 LT-06 GP-17"),
        ["etw-kernel"] = Ids("LT-09 LT-10 LT-11 LT-12 CP-17 CP-18"),
        ["guardian"] = Ids("SY-05 SY-06 SY-10 SY-11 RM-21"),
        ["network"] = Ids("NW-01 NW-02 NW-03 NW-04 NW-05 NW-06"),
        ["input"] = Ids("LT-07 LT-08"),
        ["quick-bench"] = Ids("DK-05"),
        ["startup"] = Ids("SY-08"),
        ["pdh"] = Ids("CP-01 CP-15 CP-16 RM-17 RM-18 RM-20"),
        ["pdh-cpu"] = Ids("CP-02 CP-04 CP-05 CP-06 CP-07 CP-11 CP-14"),
        ["pdh-disk"] = Ids("DK-07 DK-08 DK-09 SY-12"),
        ["pdh-gpu"] = Ids("GP-18"),
        ["memory"] = Ids("RM-03 RM-04 RM-19")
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
            else if (metric.State == MetricState.Bridge && string.IsNullOrWhiteSpace(metric.Collector))
                problems.Add($"{metric.Id} is a bridge without a collector.");
        }

        problems.AddRange(owners.Keys.Where(id => catalog.Find(id) is null).Select(id => $"{id} is published but missing from the catalog."));
        return problems;
    }

    private static string[] Ids(string ids) => ids.Split(' ', StringSplitOptions.RemoveEmptyEntries);
}
