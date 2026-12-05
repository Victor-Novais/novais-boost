using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class CrashAfterAdjustmentTests
{
    private static readonly DateTimeOffset AppliedAt = DateTimeOffset.UnixEpoch.AddHours(4);

    [Fact]
    public void SuggestsOnlyTheNewestContiguousAppliedGroupWhenAGameCrashFollowsIt()
    {
        var tweaks = new[] { Tweak("cpu-1", "CPU"), Tweak("network-1", "Network"), Tweak("network-2", "Network") };
        var snapshot = new SnapshotInfo("fixture", 3, 1, false) { TweakIds = ["cpu-1", "network-1", "network-2"] };
        var crash = new GameCrashEvent(AppliedAt.AddMinutes(3), @"C:\Games\game.exe", "game.exe", 1000);
        var latestCrash = crash with { Timestamp = AppliedAt.AddMinutes(6) };

        var result = CrashAfterAdjustment.Find(snapshot, tweaks, [latestCrash, crash], AppliedAt);

        Assert.NotNull(result);
        Assert.Equal("Network", result.Category);
        Assert.Equal(["network-2", "network-1"], result.TweakIds);
        Assert.Equal(latestCrash.Timestamp, result.CrashAt);
    }

    [Fact]
    public void DoesNotSuggestForCrashesBeforeTheBackupOrAnIncompleteSnapshot()
    {
        var tweaks = new[] { Tweak("cpu-1", "CPU") };
        var active = new SnapshotInfo("fixture", 1, 1, false) { TweakIds = ["cpu-1"] };
        var pending = active with { Pending = true };
        var oldCrash = new GameCrashEvent(AppliedAt.AddMinutes(-1), null, "game.exe", 1002);
        var simultaneousCrash = oldCrash with { Timestamp = AppliedAt };

        Assert.Null(CrashAfterAdjustment.Find(active, tweaks, [oldCrash], AppliedAt));
        Assert.Null(CrashAfterAdjustment.Find(active, tweaks, [simultaneousCrash], AppliedAt));
        Assert.Null(CrashAfterAdjustment.Find(pending, tweaks, [oldCrash with { Timestamp = AppliedAt.AddMinutes(1) }], AppliedAt));
    }

    [Fact]
    public void MissingOrUnrecognizedHistoryDoesNotProduceASuggestion()
    {
        var snapshot = new SnapshotInfo("fixture", 1, 1, false) { TweakIds = ["missing-id"] };
        var crash = new GameCrashEvent(AppliedAt.AddMinutes(1), null, "game.exe", 1002);

        Assert.Null(CrashAfterAdjustment.Find(null, [], [crash], AppliedAt));
        Assert.Null(CrashAfterAdjustment.Find(snapshot, [], [crash], AppliedAt));
        Assert.Null(CrashAfterAdjustment.Find(snapshot, [Tweak("missing-id", "GPU")], [], AppliedAt));
    }

    private static TweakDefinition Tweak(string id, string group) =>
        new(id, $"{id}.name", $"{id}.description", group, TweakLevel.Safe, TweakEvidence.Documented,
            $"{id}.risk", false, new TweakCompatibility([], []), []);
}
