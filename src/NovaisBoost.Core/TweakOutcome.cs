namespace NovaisBoost.Core;

public enum TweakOutcomeStatus
{
    AppliedVerified,
    AppliedUnverified,
    AlreadySet,
    Skipped,
    Failed,
    Reverted
}

public enum TweakOutcomeReason
{
    Hardware,
    AntiCheat,
    WindowsVersion,
    Level,
    Experimental,
    UserDeselected,
    Unreadable
}

/// <summary>A stable, machine-readable result for one tweak in an optimization run.</summary>
public sealed record TweakOutcome(
    string TweakId,
    TweakOutcomeStatus Status,
    TweakOutcomeReason? Reason = null);
