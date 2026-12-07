namespace NovaisBoost.Core;

/// <summary>The first thing that still stops this installation from sending run reports to the beta receiver.</summary>
public enum BetaReadinessState
{
    NoInvitation,
    InvalidInvitation,
    ConsentNotAsked,
    ConsentDeclined,
    ConsentForAnotherReceiver,
    MissingPcName,
    MissingInstallationId,
    Ready
}

/// <summary>
/// Explains, in the order a tester meets them, why reports are not leaving the PC: no invitation, an invalid one, consent not
/// asked or declined, consent given to an older receiver, or the PC name and installation ID that the receiver requires.
/// </summary>
public static class BetaReadiness
{
    public static BetaReadinessState Check(AppSettings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        var beta = settings.BetaOrDefault;
        if (string.IsNullOrWhiteSpace(beta.Endpoint) && string.IsNullOrWhiteSpace(beta.Code))
            return BetaReadinessState.NoInvitation;
        if (!BetaInvitation.IsValidEndpoint(beta.Endpoint) || !BetaInvitation.IsValidCode(beta.Code))
            return BetaReadinessState.InvalidInvitation;
        if (!beta.Prompted)
            return BetaReadinessState.ConsentNotAsked;
        if (!beta.Enabled)
            return BetaReadinessState.ConsentDeclined;
        if (!string.Equals(beta.ConsentEndpoint, beta.Endpoint, StringComparison.Ordinal))
            return BetaReadinessState.ConsentForAnotherReceiver;
        if (string.IsNullOrWhiteSpace(beta.PcName))
            return BetaReadinessState.MissingPcName;
        if (!Guid.TryParse(beta.InstallationId, out _))
            return BetaReadinessState.MissingInstallationId;
        return BetaReadinessState.Ready;
    }

    /// <summary>The i18n key that explains <paramref name="state"/> to the tester.</summary>
    public static string TextKey(BetaReadinessState state) =>
        "beta.status.state." + char.ToLowerInvariant(state.ToString()[0]) + state.ToString()[1..];
}
