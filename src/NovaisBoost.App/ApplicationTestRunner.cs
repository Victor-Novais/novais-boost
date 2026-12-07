using System.Text.Json;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record ApplicationTestSnapshot(IReadOnlyDictionary<string, string> Values);

internal sealed record ApplicationTestApplyResult(string TweakId, TweakOutcome Outcome, bool BackupCreated);

internal sealed record ApplicationTestRow(
    string Scope,
    string TweakId,
    string Name,
    TweakOutcomeStatus ApplyStatus,
    bool BackupCreated,
    bool ReadVerified,
    bool Reverted,
    bool StateMatches,
    string? Error = null)
{
    public bool RevertedClean => Reverted && StateMatches;
}

internal sealed record ApplicationTestReport(
    IReadOnlyList<ApplicationTestRow> Results,
    bool Complete,
    int CatalogAdjustments,
    int IndividualResultsKnown,
    int IndividuallyRevertedClean);

internal interface IApplicationTestOperations
{
    bool CanStart { get; }
    bool CanContinue { get; }
    ApplicationTestSnapshot Capture(IReadOnlyList<TweakDefinition> tweaks);
    IReadOnlyList<ApplicationTestApplyResult> Apply(IReadOnlyList<TweakDefinition> tweaks);
    IReadOnlySet<string> Verify(IReadOnlyList<TweakDefinition> tweaks);
    bool Revert(IReadOnlyList<TweakDefinition> tweaks);
    IReadOnlySet<string> Compare(IReadOnlyList<TweakDefinition> tweaks, ApplicationTestSnapshot before);
}

internal sealed class ApplicationTestRunner(IApplicationTestOperations operations)
{
    internal ApplicationTestReport Run(IEnumerable<TweakDefinition> source)
    {
        var catalog = source.GroupBy(tweak => tweak.Id, StringComparer.Ordinal)
            .Select(group => group.First()).ToArray();
        var rows = new List<ApplicationTestRow>();
        var complete = true;

        if (!operations.CanStart)
        {
            AddFailedRows("individual", catalog, rows, Strings.T("applicationTest.activeBackup"));
            return new(rows, false, catalog.Length, rows.Count, 0);
        }

        var safeToContinue = true;
        foreach (var level in Enum.GetValues<TweakLevel>())
        {
            var selected = TweakLevels.Select(catalog, level);
            if (!RunTrial($"level:{level}", selected, rows, ref complete))
            {
                complete = false;
                safeToContinue = false;
                break;
            }
        }

        if (safeToContinue)
        {
            foreach (var tweak in catalog)
            {
                if (!RunTrial("individual", [tweak], rows, ref complete))
                {
                    complete = false;
                    break;
                }
            }
        }

        var individual = rows.Where(row => row.Scope == "individual").ToArray();
        return new(rows, complete, catalog.Length,
            individual.Length,
            individual.Count(row => row.RevertedClean));
    }

    private bool RunTrial(string scope, IReadOnlyList<TweakDefinition> tweaks,
        List<ApplicationTestRow> rows, ref bool complete)
    {
        if (tweaks.Count == 0)
            return operations.CanContinue;

        ApplicationTestSnapshot before;
        try
        {
            before = operations.Capture(tweaks);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            complete = false;
            AddFailedRows(scope, tweaks, rows, error.Message);
            return false;
        }

        IReadOnlyList<ApplicationTestApplyResult> applied;
        string? applyError = null;
        try
        {
            applied = operations.Apply(tweaks);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            applied = [];
            complete = false;
            applyError = error.Message;
        }

        IReadOnlySet<string> verified;
        try
        {
            verified = operations.Verify(tweaks);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            verified = new HashSet<string>(StringComparer.Ordinal);
            complete = false;
        }

        var reverted = false;
        try
        {
            reverted = operations.Revert(tweaks);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            complete = false;
        }

        IReadOnlySet<string> matches;
        try
        {
            matches = operations.Compare(tweaks, before);
        }
        catch (Exception error) when (error is not OutOfMemoryException)
        {
            matches = new HashSet<string>(StringComparer.Ordinal);
            complete = false;
        }

        var resultsById = applied.GroupBy(result => result.TweakId, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last(), StringComparer.Ordinal);
        foreach (var tweak in tweaks)
        {
            resultsById.TryGetValue(tweak.Id, out var result);
            var readVerified = verified.Contains(tweak.Id);
            var status = result?.Outcome.Status ?? TweakOutcomeStatus.Failed;
            if (status == TweakOutcomeStatus.AppliedVerified && !readVerified)
                status = TweakOutcomeStatus.AppliedUnverified;
            rows.Add(new(scope, tweak.Id, tweak.DisplayName, status, result?.BackupCreated == true,
                readVerified, reverted, matches.Contains(tweak.Id), result?.Outcome.Error ?? applyError));
        }
        var restored = tweaks.All(tweak => matches.Contains(tweak.Id));
        if (!reverted || !restored || !operations.CanContinue)
            complete = false;
        return reverted && restored && operations.CanContinue;
    }

    private static void AddFailedRows(string scope, IReadOnlyList<TweakDefinition> tweaks,
        List<ApplicationTestRow> rows, string error)
    {
        foreach (var tweak in tweaks)
            rows.Add(new(scope, tweak.Id, tweak.DisplayName, TweakOutcomeStatus.Failed,
                false, false, false, false, error));
    }
}

internal sealed class TweakEngineApplicationTestOperations(AppServices app) : IApplicationTestOperations
{
    private static readonly JsonSerializerOptions StateJson = new(JsonSerializerDefaults.General);
    private readonly TweakEngine _engine = app.Engine;

    public bool CanStart => app.Snapshots.GetActive() is null;
    public bool CanContinue => app.Snapshots.GetActive()?.Pending != true;

    public ApplicationTestSnapshot Capture(IReadOnlyList<TweakDefinition> tweaks) =>
        new(tweaks.ToDictionary(tweak => tweak.Id, SerializeCurrent, StringComparer.Ordinal));

    public IReadOnlyList<ApplicationTestApplyResult> Apply(IReadOnlyList<TweakDefinition> tweaks)
    {
        var results = new List<ApplicationTestApplyResult>(tweaks.Count);
        foreach (var tweak in tweaks)
        {
            try
            {
                var reviewed = _engine.Detect(tweak);
                var result = _engine.ApplyWithOutcome(tweak, reviewed);
                var backupCreated = app.Snapshots.GetActive()?.TweakIds.Contains(tweak.Id, StringComparer.Ordinal) == true;
                results.Add(new(tweak.Id, result.Outcome, backupCreated));
            }
            catch (Exception error) when (error is not OutOfMemoryException)
            {
                results.Add(new(tweak.Id,
                    new TweakOutcome(tweak.Id, TweakOutcomeStatus.Failed, Error: error.Message), false));
                if (!CanContinue)
                    break;
            }
        }
        return results;
    }

    public IReadOnlySet<string> Verify(IReadOnlyList<TweakDefinition> tweaks) => tweaks
        .Where(tweak => _engine.Detect(tweak).Count == 0)
        .Select(tweak => tweak.Id).ToHashSet(StringComparer.Ordinal);

    public bool Revert(IReadOnlyList<TweakDefinition> tweaks)
    {
        var review = _engine.RevertAll(dryRun: true);
        _engine.RevertAll(dryRun: false, reviewedChanges: review);
        return true;
    }

    public IReadOnlySet<string> Compare(IReadOnlyList<TweakDefinition> tweaks, ApplicationTestSnapshot before)
    {
        var after = Capture(tweaks);
        return tweaks.Where(tweak => before.Values.TryGetValue(tweak.Id, out var value) &&
                after.Values.TryGetValue(tweak.Id, out var restored) && value == restored)
            .Select(tweak => tweak.Id).ToHashSet(StringComparer.Ordinal);
    }

    private string SerializeCurrent(TweakDefinition tweak) => JsonSerializer.Serialize(_engine.Detect(tweak), StateJson);
}
