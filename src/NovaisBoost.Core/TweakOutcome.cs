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
    Unreadable,
    ManagedPc
}

/// <summary>A stable, machine-readable result for one tweak in an optimization run.</summary>
public sealed record TweakOutcome(
    string TweakId,
    TweakOutcomeStatus Status,
    TweakOutcomeReason? Reason = null,
    TweakValueOutcome[]? Values = null,
    string? Error = null);

public sealed record TweakValueOutcome(
    string Target,
    string ValueBefore,
    string ValueExpected,
    string? ValueAfter,
    bool? Verified,
    TweakOutcomeReason? Reason = null,
    string? Error = null);

/// <summary>Engine result with the original exception retained for callers that need legacy throw behavior.</summary>
public sealed record TweakApplyResult(
    TweakOutcome Outcome,
    IReadOnlyList<SettingChange> Changes,
    Exception? Failure = null);
