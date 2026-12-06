using NovaisBoost.Core;

namespace NovaisBoost.App;

internal static class TweakOutcomeText
{
    public static string Reason(TweakOutcomeReason reason)
    {
        var name = reason.ToString();
        var key = $"tweakOutcome.reason.{char.ToLowerInvariant(name[0])}{name[1..]}";
        return Strings.T(key);
    }
}
