namespace NovaisBoost.Core;

/// <summary>Single gate for beta network work. Callers must route every transport through this policy.</summary>
public static class BetaConsentGate
{
    public static bool IsAllowed(AppSettings settings)
    {
        var beta = settings.BetaOrDefault;
        return beta.Enabled && beta.Prompted && BetaInvitation.IsValidEndpoint(beta.Endpoint) &&
            !BetaInvitation.IsLegacyAppsScriptEndpoint(beta.Endpoint) && BetaInvitation.IsValidCode(beta.Code) &&
            string.Equals(beta.ConsentEndpoint, beta.Endpoint, StringComparison.Ordinal);
    }

    /// <summary>Runs the supplied transport action only after explicit consent to the currently configured receiver.</summary>
    public static bool RunIfAllowed(AppSettings settings, Action networkCall)
    {
        ArgumentNullException.ThrowIfNull(networkCall);
        if (!IsAllowed(settings))
            return false;
        networkCall();
        return true;
    }
}
