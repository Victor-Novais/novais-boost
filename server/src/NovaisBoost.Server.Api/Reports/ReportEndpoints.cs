using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Http;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.Api.Reports;

public static class ReportEndpoints
{
    private static readonly JsonSerializerOptions ReportSerializerOptions = CreateReportSerializerOptions();

    public static IEndpointRouteBuilder MapReportEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/v1/reports", ReceiveReportAsync)
            .AllowAnonymous()
            .WithName("ReceiveReport");

        return endpoints;
    }

    private static async Task<IResult> ReceiveReportAsync(
        HttpContext context,
        HttpRequest request,
        IReportIngestionStore store,
        IInstallationTokenProtector tokenProtector,
        CancellationToken cancellationToken)
    {
        if (!TryReadBearerToken(context, out var bearerToken) || !tokenProtector.TryHash(bearerToken, out var tokenHash))
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
        }

        var installationLookup = await store.FindInstallationByTokenHashAsync(tokenHash, cancellationToken);
        switch (installationLookup.Status)
        {
            case ReportInstallationLookupStatus.Unavailable:
                return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "O recebimento de relatórios não está disponível.");
            case ReportInstallationLookupStatus.NotFound:
                context.Response.Headers.WWWAuthenticate = "Bearer";
                return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
            case ReportInstallationLookupStatus.Revoked:
                return Problem(StatusCodes.Status403Forbidden, "revoked", "A instalação foi revogada.");
            case ReportInstallationLookupStatus.Active when installationLookup.Installation is not null:
                break;
            default:
                return Problem(StatusCodes.Status500InternalServerError, "report_rejected", "Não foi possível receber o relatório.");
        }

        var requestBody = await ReadRequestBodyAsync(request.Body, cancellationToken);
        if (requestBody is null)
        {
            return Problem(
                StatusCodes.Status413PayloadTooLarge,
                "payload_too_large",
                "O relatório excede o tamanho máximo permitido.");
        }

        var sha256 = Convert.ToHexStringLower(SHA256.HashData(requestBody));
        RunReport? report;
        try
        {
            report = JsonSerializer.Deserialize<RunReport>(requestBody, ReportSerializerOptions);
        }
        catch (JsonException)
        {
            CryptographicOperations.ZeroMemory(requestBody);
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "O relatório está ausente ou inválido.");
        }
        CryptographicOperations.ZeroMemory(requestBody);

        if (report is null)
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "O relatório está ausente ou inválido.");
        }

        var validationErrors = RunReportValidator.Validate(report);
        if (validationErrors.Count > 0)
        {
            var errorType = validationErrors.Any(error => error.Code == "payload_too_large")
                ? "payload_too_large"
                : validationErrors.Any(error => error.Code == "consent_missing")
                    ? "consent_missing"
                    : "invalid_schema";
            var statusCode = errorType == "payload_too_large"
                ? StatusCodes.Status413PayloadTooLarge
                : StatusCodes.Status400BadRequest;
            return Problem(statusCode, errorType, ValidationTitle(errorType));
        }

        var installation = installationLookup.Installation!;
        if (report.Identification.InstallationId != installation.InstallationId)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
        }

        if (!string.Equals(report.Identification.PcName, installation.PcName, StringComparison.Ordinal))
        {
            return Problem(StatusCodes.Status400BadRequest, "pc_name_mismatch", "O nome do PC não corresponde à instalação.");
        }

        var redactedReport = RunReportPrivacyRedactor.Redact(report, "[redigido]");
        var redactedJson = RunReportJson.Serialize(redactedReport);
        var stored = await store.StoreAsync(
            installation.InstallationId,
            report.SchemaVersion,
            sha256,
            redactedJson,
            cancellationToken);

        return stored.Status switch
        {
            StoredReportStatus.Accepted => Accepted(stored.RunId, duplicate: false),
            StoredReportStatus.Duplicate => Accepted(stored.RunId, duplicate: true),
            StoredReportStatus.Unavailable => Problem(
                StatusCodes.Status503ServiceUnavailable,
                "store_unavailable",
                "O recebimento de relatórios não está disponível."),
            _ => Problem(StatusCodes.Status500InternalServerError, "report_rejected", "Não foi possível receber o relatório.")
        };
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

    private static async ValueTask<byte[]?> ReadRequestBodyAsync(Stream body, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16_384];
        try
        {
            while (true)
            {
                var bytesRead = await body.ReadAsync(chunk, cancellationToken);
                if (bytesRead == 0)
                {
                    return buffer.ToArray();
                }

                if (buffer.Length + bytesRead > RunReportValidator.MaximumPayloadBytes)
                {
                    return null;
                }

                await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(chunk);
            CryptographicOperations.ZeroMemory(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        }
    }

    private static JsonSerializerOptions CreateReportSerializerOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }

    private static IResult Accepted(Guid runId, bool duplicate) =>
        Results.Json(new ReportAcceptedResponse(runId, duplicate), statusCode: StatusCodes.Status202Accepted);

    private static string ValidationTitle(string type) => type switch
    {
        "payload_too_large" => "O relatório excede o tamanho máximo permitido.",
        "consent_missing" => "O consentimento explícito é obrigatório.",
        _ => "O relatório não corresponde ao schema aceito."
    };

    private static IResult Problem(int statusCode, string type, string title) =>
        Results.Problem(
            statusCode: statusCode,
            type: $"https://novais.invalid/problems/{type}",
            title: title);
}

public sealed record ReportAcceptedResponse(Guid RunId, bool Duplicate);
