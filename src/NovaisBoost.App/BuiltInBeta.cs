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
        return BetaInvitation.FromBuiltIn(values.GetValueOrDefault("NovaisBetaEndpoint"), values.GetValueOrDefault("NovaisBetaCode"));
    }

    /// <summary>Saves the built-in receiver when this PC has none, so the one-time consent screen can be shown.</summary>
    internal static bool Apply(AppServices app, BetaInvitation? builtIn = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        if (BetaInvitation.WithBuiltIn(app.Settings, builtIn ?? Invitation) is not { } updated)
            return false;
        updated.Save(app.DataDirectory);
        app.Log.Info(Strings.T("beta.builtInApplied"));
        return true;
    }

    /// <summary>After the one-time consent, every report is sent without asking again.</summary>
    internal static Task<bool> ApproveAutomatically(string summary, string json) => Task.FromResult(true);
}
