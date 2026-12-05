namespace NovaisBoost.Core;

public sealed record GameThreadPlacementGame(string Game, int ContextSwitches, int PreferredSwitches)
{
    public double OutsidePreferredPercent => ContextSwitches == 0 ? 0 :
        (ContextSwitches - PreferredSwitches) * 100d / ContextSwitches;
}

public sealed record GameThreadPlacementReport(string PlacementClass, IReadOnlyList<GameThreadPlacementGame> Games,
    IReadOnlyList<Finding> Findings);

/// <summary>
/// Attributes ETW CSwitch events to known game executables and compares the entering processor with a verified
/// preferred CPU set. This is an observation of scheduler switches, not CPU time or proof of a performance impact.
/// </summary>
public sealed class GameThreadPlacementAccumulator
{
    public const double FindingThresholdPercent = 5;
    public const int MinimumSwitchesForFinding = 100;
    private readonly string _placementClass;
    private readonly CpuSetInfo[] _processorOrder;
    private readonly HashSet<uint> _preferredSetIds;
    private readonly Dictionary<string, string> _gamesByExecutable;
    private readonly Dictionary<string, Counts> _counts = new(StringComparer.OrdinalIgnoreCase);

    public GameThreadPlacementAccumulator(CpuModelMatch? model, CpuTopology? topology, IEnumerable<GameDefinition> games)
    {
        ArgumentNullException.ThrowIfNull(games);
        if (model is { X3d: true, ExpectedTopology: ExpectedCpuTopology.AsymmetricCache } && topology is { HasAsymmetricCache: true } &&
            topology.GroupCacheBytes is { Count: > 1 } && topology.GameSets() is { Count: > 0 } x3dSets)
        {
            _placementClass = "x3d-vcache";
            _preferredSetIds = x3dSets.ToHashSet();
        }
        else if (model is { Hybrid: true } && topology is { IsHybrid: true } && topology.GameSets() is { Count: > 0 } hybridSets)
        {
            _placementClass = "hybrid-p-core";
            _preferredSetIds = hybridSets.ToHashSet();
        }
        else
        {
            _placementClass = string.Empty;
            _preferredSetIds = [];
        }

        _processorOrder = topology?.Sets.OrderBy(set => set.Group).ThenBy(set => set.LogicalProcessorIndex).ToArray() ?? [];
        if (_processorOrder.Select(set => set.Group).Distinct().Count() != 1 ||
            _processorOrder.Select(set => (int)set.LogicalProcessorIndex).Where((index, position) => index != position).Any() ||
            _processorOrder.GroupBy(set => (set.Group, set.LogicalProcessorIndex)).Any(group => group.Count() != 1))
        {
            _placementClass = string.Empty;
            _preferredSetIds.Clear();
        }

        _gamesByExecutable = games.Where(game => !game.Id.Equals("obs", StringComparison.OrdinalIgnoreCase))
            .SelectMany(game => game.Executables.Select(executable => (Executable: Normalize(executable), game.Name)))
            .Where(entry => entry.Executable.Length > 0)
            .GroupBy(entry => entry.Executable, StringComparer.OrdinalIgnoreCase)
            .ToDictionary(group => group.Key, group => group.First().Name, StringComparer.OrdinalIgnoreCase);
    }

    public bool IsAvailable => _placementClass.Length > 0 && _processorOrder.Length > 0;

    public void Add(KernelEvent item)
    {
        if (!IsAvailable || item.Kind != KernelEventKind.ContextSwitch || item.ThreadId <= 0 || item.Processor < 0 ||
            item.Processor >= _processorOrder.Length || string.IsNullOrWhiteSpace(item.ProcessName))
            return;

        var executable = Normalize(item.ProcessName);
        if (!_gamesByExecutable.TryGetValue(executable, out var game))
            return;

        if (!_counts.TryGetValue(game, out var counts))
            _counts.Add(game, counts = new Counts());
        counts.ContextSwitches++;
        if (_preferredSetIds.Contains(_processorOrder[item.Processor].Id))
            counts.PreferredSwitches++;
    }

    public GameThreadPlacementReport? Build()
    {
        if (!IsAvailable)
            return null;

        var games = _counts.OrderBy(pair => pair.Key, StringComparer.OrdinalIgnoreCase)
            .Select(pair => new GameThreadPlacementGame(pair.Key, pair.Value.ContextSwitches, pair.Value.PreferredSwitches)).ToArray();
        var findings = new List<Finding>();
        foreach (var game in games.Where(game => game.ContextSwitches >= MinimumSwitchesForFinding &&
                     game.OutsidePreferredPercent > FindingThresholdPercent))
        {
            var detail = Strings.T("kernel.gamePlacementDetail", game.OutsidePreferredPercent, game.ContextSwitches);
            var advice = Strings.T("kernel.gamePlacementAdvice");
            if (_placementClass == "x3d-vcache")
                findings.Add(new Finding("game-placement-vcache", Severity.Warning,
                    Strings.T("kernel.gamePlacementVcacheTitle", game.Game), detail, advice,
                    "Windows ETW CSwitch + CPU Sets + processor topology"));
            else
                findings.Add(new Finding("game-placement-e-core", Severity.Warning,
                    Strings.T("kernel.gamePlacementECoreTitle", game.Game), detail, advice,
                    "Windows ETW CSwitch + CPU Sets + processor topology"));
        }
        return new GameThreadPlacementReport(_placementClass, games, findings);
    }

    private static string Normalize(string executable)
    {
        return WindowsPath.GetFileNameWithoutExtension(executable.Trim().Trim('"'));
    }

    private sealed class Counts
    {
        public int ContextSwitches;
        public int PreferredSwitches;
    }
}
