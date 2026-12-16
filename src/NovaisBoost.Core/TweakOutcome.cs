namespace NovaisBoost.Core;

/// <summary>Engine result with the original exception retained for callers that need legacy throw behavior.</summary>
public sealed record TweakApplyResult(
    TweakOutcome Outcome,
    IReadOnlyList<SettingChange> Changes,
    Exception? Failure = null);
