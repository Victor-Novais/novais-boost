using Microsoft.AspNetCore.Http;

namespace NovaisBoost.Server.Api.Installations;

public static class InstallationBearerAuthenticator
{
    private const string LookupContextKey = "NovaisBoost.InstallationTokenLookup";

    public static async ValueTask<InstallationTokenLookup> AuthenticateAsync(
        HttpContext context,
        IInstallationTokenStore installations,
        IInstallationTokenProtector tokenProtector,
        CancellationToken cancellationToken)
    {
        if (context.Items.TryGetValue(LookupContextKey, out var cached) && cached is InstallationTokenLookup cachedLookup)
        {
            return cachedLookup;
        }

        if (!TryReadBearerToken(context, out var bearerToken) || !tokenProtector.TryHash(bearerToken, out var tokenHash))
        {
            var notFound = new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound);
            CacheLookup(context, notFound);
            return notFound;
        }

        var lookup = await installations.FindByTokenHashAsync(tokenHash, cancellationToken);
        CacheLookup(context, lookup);
        return lookup;
    }

    public static void CacheLookup(HttpContext context, InstallationTokenLookup lookup) =>
        context.Items[LookupContextKey] = lookup;

    private static bool TryReadBearerToken(HttpContext context, out string token)
    {
        token = string.Empty;
        var authorization = context.Request.Headers.Authorization.ToString();
        const string prefix = "Bearer ";
        if (!authorization.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        token = authorization[prefix.Length..].Trim();
        return token.Length > 0;
    }
}
