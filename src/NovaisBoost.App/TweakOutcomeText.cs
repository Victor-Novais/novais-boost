using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class TweakOutcomeText
{
    public static string Status(TweakOutcomeStatus status)
    {
        var name = status.ToString();
        var key = $"tweakOutcome.status.{char.ToLowerInvariant(name[0])}{name[1..]}";
        return Strings.T(key);
    }

    public static string Reason(TweakOutcomeReason reason)
    {
        var name = reason.ToString();
        var key = $"tweakOutcome.reason.{char.ToLowerInvariant(name[0])}{name[1..]}";
        return Strings.T(key);
    }
}
