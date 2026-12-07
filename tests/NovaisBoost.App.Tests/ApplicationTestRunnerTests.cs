using NovaisBoost.App;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class ApplicationTestRunnerTests
{
    [Fact]
    public void RunsEveryLevelThenEveryAdjustmentAndRestoresEachState()
    {
        var catalog = new[]
        {
            Tweak("safe", TweakLevel.Safe),
            Tweak("competitive", TweakLevel.Competitive),
            Tweak("extreme", TweakLevel.Extreme),
            Tweak("experimental", TweakLevel.Safe, TweakEvidence.Experimental)
        };
        var operations = new FakeOperations();

        var report = new ApplicationTestRunner(operations).Run(catalog);

        Assert.True(report.Complete);
        Assert.Equal(4, report.CatalogAdjustments);
        Assert.Equal(4, report.IndividualResultsKnown);
        Assert.Equal(4, report.IndividuallyRevertedClean);
        Assert.Equal(10, report.Results.Count);
        Assert.Equal(4, report.Results.Count(row => row.Scope == "individual"));
        Assert.All(report.Results, row =>
        {
            Assert.Equal(TweakOutcomeStatus.AppliedVerified, row.ApplyStatus);
            Assert.True(row.BackupCreated);
            Assert.True(row.ReadVerified);
            Assert.True(row.RevertedClean);
        });

        Assert.Equal(["safe"], ResultsFor(report, "level:Safe"));
        Assert.Equal(["safe", "competitive"], ResultsFor(report, "level:Competitive"));
        Assert.Equal(["safe", "competitive", "extreme"], ResultsFor(report, "level:Extreme"));
        Assert.Equal(catalog.Select(tweak => tweak.Id), ResultsFor(report, "individual"));
        Assert.Equal(7, operations.Trials.Count);
        Assert.All(operations.Trials, trial => Assert.Equal(
            ["capture", "backup", "apply", "verify", "revert", "compare"], trial.Select(item => item.Stage).Distinct().ToArray()));
    }

    [Fact]
    public void ActiveBackupRefusesToStartAndReportsEveryIndividualAsUntested()
    {
        var operations = new FakeOperations { CanStart = false };
        var catalog = new[] { Tweak("one", TweakLevel.Safe), Tweak("two", TweakLevel.Extreme) };

        var report = new ApplicationTestRunner(operations).Run(catalog);

        Assert.False(report.Complete);
        Assert.Equal(2, report.IndividualResultsKnown);
        Assert.Equal(2, report.Results.Count);
        Assert.All(report.Results, row => Assert.False(row.RevertedClean));
        Assert.Empty(operations.Trials);
    }

    [Fact]
    public void DetectsWhenReversionDoesNotMatchTheInitialState()
    {
        var operations = new FakeOperations { LeaveAppliedOnRevert = "one" };
        var report = new ApplicationTestRunner(operations).Run([Tweak("one", TweakLevel.Safe)]);

        var result = Assert.Single(report.Results, row => row.Scope == "level:Safe");
        Assert.False(report.Complete);
        Assert.False(result.StateMatches);
        Assert.False(result.RevertedClean);
        Assert.Equal(0, report.IndividuallyRevertedClean);
        Assert.Single(operations.Trials);
    }

    [Fact]
    public void FakeFlowCoversEveryDefinedCatalogAdjustmentIndividually()
    {
        var catalog = TweakCatalog.LoadEmbedded()
            .Concat(TweakCatalog.LoadDynamicTemplates())
            .Append(AmdProfiles.Competitive()).ToArray();
        Assert.Equal(74, catalog.Length);
        var report = new ApplicationTestRunner(new FakeOperations()).Run(catalog);

        Assert.True(report.Complete);
        Assert.Equal(catalog.Length, report.CatalogAdjustments);
        Assert.Equal(catalog.Length, report.IndividualResultsKnown);
        Assert.Equal(catalog.Length, report.IndividuallyRevertedClean);
        Assert.Equal(catalog.Select(tweak => tweak.Id).Order(StringComparer.Ordinal),
            report.Results.Where(row => row.Scope == "individual").Select(row => row.TweakId).Order(StringComparer.Ordinal));
        Assert.All(report.Results, row => Assert.True(row.RevertedClean));
    }

    private static string[] ResultsFor(ApplicationTestReport report, string scope) =>
        report.Results.Where(row => row.Scope == scope).Select(row => row.TweakId).ToArray();

    private static TweakDefinition Tweak(string id, TweakLevel level, TweakEvidence evidence = TweakEvidence.Documented) =>
        new(id, id, "description", "test", level, evidence, "low", false, new([], []), []);

    private sealed class FakeOperations : IApplicationTestOperations
    {
        private readonly Dictionary<string, string> _states = new(StringComparer.Ordinal);

        public bool CanStart { get; set; } = true;
        public bool CanContinue => true;
        public string? LeaveAppliedOnRevert { get; set; }
        public List<List<(string Stage, string Id)>> Trials { get; } = [];
        private List<(string Stage, string Id)> Current { get; set; } = [];

        public ApplicationTestSnapshot Capture(IReadOnlyList<TweakDefinition> tweaks)
        {
            Current.AddRange(tweaks.Select(tweak => ("capture", tweak.Id)));
            foreach (var tweak in tweaks)
                _states.TryAdd(tweak.Id, "before");
            return new(tweaks.ToDictionary(tweak => tweak.Id, tweak => _states[tweak.Id], StringComparer.Ordinal));
        }

        public IReadOnlyList<ApplicationTestApplyResult> Apply(IReadOnlyList<TweakDefinition> tweaks)
        {
            foreach (var tweak in tweaks)
            {
                Current.Add(("backup", tweak.Id));
                Current.Add(("apply", tweak.Id));
                _states[tweak.Id] = "applied";
            }
            return tweaks.Select(tweak => new ApplicationTestApplyResult(tweak.Id,
                new TweakOutcome(tweak.Id, TweakOutcomeStatus.AppliedVerified), true)).ToArray();
        }

        public IReadOnlySet<string> Verify(IReadOnlyList<TweakDefinition> tweaks)
        {
            Current.AddRange(tweaks.Select(tweak => ("verify", tweak.Id)));
            return tweaks.Where(tweak => _states[tweak.Id] == "applied")
                .Select(tweak => tweak.Id).ToHashSet(StringComparer.Ordinal);
        }

        public bool Revert(IReadOnlyList<TweakDefinition> tweaks)
        {
            Current.AddRange(tweaks.Select(tweak => ("revert", tweak.Id)));
            foreach (var tweak in tweaks.Where(tweak => tweak.Id != LeaveAppliedOnRevert))
                _states[tweak.Id] = "before";
            return true;
        }

        public IReadOnlySet<string> Compare(IReadOnlyList<TweakDefinition> tweaks, ApplicationTestSnapshot before)
        {
            Current.AddRange(tweaks.Select(tweak => ("compare", tweak.Id)));
            var matches = tweaks.Where(tweak => before.Values[tweak.Id] == _states[tweak.Id])
                .Select(tweak => tweak.Id).ToHashSet(StringComparer.Ordinal);
            Trials.Add(Current);
            Current = [];
            return matches;
        }

    }
}
