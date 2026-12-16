using Microsoft.AspNetCore.Http;

namespace NovaisBoost.Server.Api.Installations;

public static class InstallationBearerAuthenticator
{
    public static async ValueTask<InstallationTokenLookup> AuthenticateAsync(
        HttpContext context,
        IInstallationTokenStore installations,
        IInstallationTokenProtector tokenProtector,
        CancellationToken cancellationToken)
    {
        if (!TryReadBearerToken(context, out var bearerToken) || !tokenProtector.TryHash(bearerToken, out var tokenHash))
        {
            return new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound);
        }

        return await installations.FindByTokenHashAsync(tokenHash, cancellationToken);
    }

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
