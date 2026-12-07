namespace NovaisBoost.Core;

/// <summary>Creates a random local installation identifier without reading hardware or account identifiers.</summary>
public static class BetaInstallationIdentity
{
    public static (string InstallationId, bool Created) Ensure(AppSettings settings, string dataDirectory, Func<Guid>? createGuid = null)
    {
        var current = settings.BetaOrDefault.InstallationId;
        if (current is not null)
        {
            if (!Guid.TryParseExact(current, "D", out var existing) || existing == Guid.Empty)
                throw new InvalidDataException(Strings.T("beta.installationIdInvalid"));
            return (current, false);
        }

        var id = (createGuid ?? Guid.NewGuid)();
        if (id == Guid.Empty)
            throw new InvalidOperationException(Strings.T("beta.installationIdInvalid"));
        var value = id.ToString("D");
        (settings with { Beta = settings.BetaOrDefault with { InstallationId = value } }).Save(dataDirectory);
        return (value, true);
    }
}
