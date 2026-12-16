using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;

namespace NovaisBoost.Server.Api.Installations;

public static class InstallationEndpoints
{
    public static IEndpointRouteBuilder MapInstallationEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/v1/installations", RegisterInstallationAsync)
            .AllowAnonymous()
            .WithName("RegisterInstallation");

        return endpoints;
    }

    private static async Task<IResult> RegisterInstallationAsync(
        InstallationRequest request,
        IInstallationRegistrationStore store,
        IInstallationTokenProtector tokenProtector,
        CancellationToken cancellationToken)
    {
        if (!TryValidate(request, out var installationId, out var pcName, out var appVersion, out var betaCode))
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_request", "A solicitação de instalação é inválida.");
        }

        if (!tokenProtector.TryIssue(out var issuedToken))
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, "token_service_unavailable", "O registro de instalações não está disponível.");
        }

        var registration = new InstallationRegistration(
            installationId,
            pcName,
            appVersion,
            issuedToken.Hash,
            TimeProvider.System.GetUtcNow());

        var result = await store.RegisterAsync(
            BetaCodeHash.Compute(betaCode),
            registration,
            cancellationToken);

        return result.Status switch
        {
            InstallationRegistrationStatus.Created => Results.Json(
                new InstallationResponse(issuedToken.Value),
                statusCode: StatusCodes.Status201Created),
            InstallationRegistrationStatus.Rotated => Results.Json(
                new InstallationResponse(issuedToken.Value),
                statusCode: StatusCodes.Status200OK),
            InstallationRegistrationStatus.InvalidBetaCode => Problem(
                StatusCodes.Status400BadRequest,
                "invalid_beta_code",
                "O código beta é inválido."),
            InstallationRegistrationStatus.RevokedBetaCode => Problem(
                StatusCodes.Status403Forbidden,
                "revoked",
                "O código beta foi revogado."),
            InstallationRegistrationStatus.Unavailable => Problem(
                StatusCodes.Status503ServiceUnavailable,
                "registration_store_unavailable",
                "O registro de instalações não está disponível."),
            _ => Problem(
                StatusCodes.Status500InternalServerError,
                "registration_failed",
                "Não foi possível registrar a instalação.")
        };
    }

    private static bool TryValidate(
        InstallationRequest request,
        out Guid installationId,
        out string pcName,
        out string appVersion,
        out string betaCode)
    {
        installationId = Guid.Empty;
        pcName = string.Empty;
        appVersion = string.Empty;
        betaCode = string.Empty;
        var requestedPcName = request.PcName;
        var requestedAppVersion = request.AppVersion;
        var requestedBetaCode = request.BetaCode;

        if (!Guid.TryParse(request.InstallationId, out installationId) || installationId == Guid.Empty ||
            requestedPcName is null || !IsValidPcName(requestedPcName) ||
            requestedAppVersion is null || string.IsNullOrWhiteSpace(requestedAppVersion) || requestedAppVersion.Length > 20 ||
            requestedBetaCode is null || string.IsNullOrWhiteSpace(requestedBetaCode) || requestedBetaCode.Length > 128)
        {
            return false;
        }

        pcName = requestedPcName;
        appVersion = requestedAppVersion;
        betaCode = requestedBetaCode;
        return true;
    }

    private static bool IsValidPcName(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        var runes = value.EnumerateRunes().ToArray();
        return runes.Length is >= 3 and <= 40 && runes.All(rune =>
            Rune.IsLetterOrDigit(rune) || rune.Value is ' ' or '-');
    }

    private static IResult Problem(int statusCode, string type, string title) =>
        Results.Problem(
            statusCode: statusCode,
            type: $"https://novais.invalid/problems/{type}",
            title: title);
}

public sealed record InstallationRequest(string? BetaCode, string? InstallationId, string? PcName, string? AppVersion);

public sealed record InstallationResponse(string Token);

public static class BetaCodeHash
{
    public static string Compute(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);
        return Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code)));
    }
}
