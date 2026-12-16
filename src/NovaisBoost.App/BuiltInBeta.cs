using System.Reflection;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Reads the beta receiver the release build embedded (see NovaisBoost.App.csproj) and offers it to this PC.</summary>
internal static class BuiltInBeta
{
    internal static BetaInvitation? Invitation { get; } = Read(typeof(BuiltInBeta).Assembly.GetCustomAttributes<AssemblyMetadataAttribute>());

    internal static BetaInvitation? Read(IEnumerable<AssemblyMetadataAttribute> metadata)
    {
        var values = metadata.GroupBy(item => item.Key, StringComparer.Ordinal)
            .ToDictionary(group => group.Key, group => group.Last().Value, StringComparer.Ordinal);
        return BetaInvitation.FromBuiltIn(values.GetValueOrDefault("NovaisServerUrl"), values.GetValueOrDefault("NovaisBetaCode"));
    }

    /// <summary>Saves the built-in receiver when this PC has none, so the one-time consent screen can be shown.</summary>
    internal static bool Apply(AppServices app, BetaInvitation? builtIn = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var settings = app.Settings;
        var invitation = builtIn ?? Invitation;
        var beta = settings.BetaOrDefault;
        var oldBetaReceiver = BetaInvitation.IsLegacyAppsScriptEndpoint(beta.Endpoint);
        var oldCommunityReceiver = BetaInvitation.IsLegacyAppsScriptEndpoint(settings.CommunityOrDefault.Endpoint);
        var oldErrorReceiver = BetaInvitation.IsLegacyAppsScriptEndpoint(settings.ErrorReportsOrDefault.Endpoint);
        var server = oldBetaReceiver || string.IsNullOrWhiteSpace(beta.Endpoint) ? invitation?.Endpoint : beta.Endpoint;
        var betaWithBuiltIn = BetaInvitation.WithBuiltIn(settings, invitation)?.Beta;
        var communityServerChanged = (settings.CommunityOrDefault.Enabled || settings.CommunityOrDefault.Prompted) &&
            !string.Equals(settings.CommunityOrDefault.Endpoint, server, StringComparison.Ordinal);
        var errorServerChanged = settings.ErrorReportsOrDefault.Enabled &&
            !string.Equals(settings.ErrorReportsOrDefault.Endpoint, server, StringComparison.Ordinal);

        if (oldBetaReceiver || oldCommunityReceiver || oldErrorReceiver || communityServerChanged || errorServerChanged)
        {
            var migrated = settings with
            {
                Beta = oldBetaReceiver
                    ? beta with
                    {
                        Endpoint = invitation?.Endpoint,
                        Code = invitation?.Code,
                        Enabled = false,
                        Prompted = false,
                        ConsentEndpoint = null
                    }
                    : betaWithBuiltIn ?? beta,
                Community = oldCommunityReceiver || communityServerChanged
                    ? settings.CommunityOrDefault with { Endpoint = null, Enabled = false, Prompted = false }
                    : settings.Community,
                ErrorReports = oldErrorReceiver || errorServerChanged
                    ? settings.ErrorReportsOrDefault with { Endpoint = null, Enabled = false }
                    : settings.ErrorReports
            };
            migrated.Save(app.DataDirectory);
            app.Log.Info(Strings.T("beta.receiverMigrated"));
            return true;
        }

        if (BetaInvitation.WithBuiltIn(settings, invitation) is not { } updated)
            return false;
        updated.Save(app.DataDirectory);
        app.Log.Info(Strings.T("beta.builtInApplied"));
        return true;
    }

    /// <summary>After the one-time consent, every report is sent without asking again.</summary>
    internal static Task<bool> ApproveAutomatically(string summary, string json) => Task.FromResult(true);
}
