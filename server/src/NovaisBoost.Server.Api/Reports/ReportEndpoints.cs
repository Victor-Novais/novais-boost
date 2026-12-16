using System.Security.Cryptography;
using System.Text;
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
            .WithName("ReceiveReport")
            .WithSummary("Recebe e valida um relatório de execução")
            .Accepts<RunReport>("application/json")
            .Produces<ReportAcceptedResponse>(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status403Forbidden, "application/problem+json")
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge, "application/problem+json")
            .ProducesProblem(StatusCodes.Status429TooManyRequests, "application/problem+json")
            .ProducesProblem(StatusCodes.Status500InternalServerError, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");
        endpoints.MapPost("/v1/errors", ReceiveErrorReportAsync)
            .AllowAnonymous()
            .WithName("ReceiveErrorReport")
            .WithSummary("Recebe um relatório de erro redigido")
            .Accepts<ErrorReport>("application/json")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status403Forbidden, "application/problem+json")
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge, "application/problem+json")
            .ProducesProblem(StatusCodes.Status429TooManyRequests, "application/problem+json")
            .ProducesProblem(StatusCodes.Status500InternalServerError, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        return endpoints;
    }

    private static async Task<IResult> ReceiveReportAsync(
        HttpContext context,
        HttpRequest request,
        IInstallationTokenStore installations,
        IReportIngestionStore store,
        IInstallationRiskStore installationRisks,
        IInstallationTokenProtector tokenProtector,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var installationLookup = await InstallationBearerAuthenticator.AuthenticateAsync(
            context,
            installations,
            tokenProtector,
            cancellationToken);
        switch (installationLookup.Status)
        {
            case InstallationTokenLookupStatus.Unavailable:
                return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "O recebimento de relatórios não está disponível.");
            case InstallationTokenLookupStatus.NotFound:
                context.Response.Headers.WWWAuthenticate = "Bearer";
                return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
            case InstallationTokenLookupStatus.Revoked:
                return Problem(StatusCodes.Status403Forbidden, "revoked", "A instalação foi revogada.");
            case InstallationTokenLookupStatus.Active when installationLookup.Installation is not null:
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
            await installationRisks.RecordInvalidSchemaAsync(installationLookup.Installation!.InstallationId,
                timeProvider.GetUtcNow(), cancellationToken);
            CryptographicOperations.ZeroMemory(requestBody);
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "O relatório está ausente ou inválido.");
        }
        CryptographicOperations.ZeroMemory(requestBody);

        if (report is null)
        {
            await installationRisks.RecordInvalidSchemaAsync(installationLookup.Installation!.InstallationId,
                timeProvider.GetUtcNow(), cancellationToken);
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "O relatório está ausente ou inválido.");
        }

        var installation = installationLookup.Installation!;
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
            if (errorType == "invalid_schema")
            {
                await installationRisks.RecordInvalidSchemaAsync(installation.InstallationId,
                    timeProvider.GetUtcNow(), cancellationToken);
            }
            return Problem(statusCode, errorType, ValidationTitle(errorType));
        }

        if (report.Identification.InstallationId != installation.InstallationId)
        {
            context.Response.Headers.WWWAuthenticate = "Bearer";
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
        }

        if (!string.Equals(report.Identification.PcName, installation.PcName, StringComparison.Ordinal))
        {
            return Problem(StatusCodes.Status400BadRequest, "pc_name_mismatch", "O nome do PC não corresponde à instalação.");
        }

        var redacted = RunReportPrivacyRedactor.Redact(report, "[redigido]", [installation.PcName]);
        var redactedReport = redacted with
        {
            Identification = redacted.Identification with { PcName = "[redigido]" }
        };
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

    private static async Task<IResult> ReceiveErrorReportAsync(
        HttpContext context,
        ErrorReport? report,
        IInstallationTokenStore installations,
        IInstallationTokenProtector tokenProtector,
        IErrorReportStore store,
        IInstallationRiskStore installationRisks,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        var installationLookup = await InstallationBearerAuthenticator.AuthenticateAsync(
            context,
            installations,
            tokenProtector,
            cancellationToken);
        switch (installationLookup.Status)
        {
            case InstallationTokenLookupStatus.Unavailable:
                return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "O recebimento de relatórios não está disponível.");
            case InstallationTokenLookupStatus.NotFound:
                context.Response.Headers.WWWAuthenticate = "Bearer";
                return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
            case InstallationTokenLookupStatus.Revoked:
                return Problem(StatusCodes.Status403Forbidden, "revoked", "A instalação foi revogada.");
            case InstallationTokenLookupStatus.Active when installationLookup.Installation is not null:
                break;
            default:
                return Problem(StatusCodes.Status500InternalServerError, "report_rejected", "Não foi possível receber o relatório.");
        }

        if (report is null || !IsValidErrorReport(report))
        {
            await installationRisks.RecordInvalidSchemaAsync(installationLookup.Installation!.InstallationId,
                timeProvider.GetUtcNow(), cancellationToken);
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "O relatório de erro é inválido.");
        }

        var installation = installationLookup.Installation!;
        var redacted = RedactErrorReport(report, installation.PcName);
        var json = JsonSerializer.Serialize(redacted, ReportSerializerOptions);
        if (Encoding.UTF8.GetByteCount(json) > RunReportValidator.MaximumPayloadBytes)
        {
            return Problem(StatusCodes.Status413PayloadTooLarge, "payload_too_large", "O relatório excede o tamanho máximo permitido.");
        }

        var storeStatus = await store.StoreAsync(
            installation.InstallationId,
            redacted,
            json,
            TimeProvider.System.GetUtcNow(),
            cancellationToken);
        return storeStatus switch
        {
            ErrorReportStoreStatus.Stored => Results.StatusCode(StatusCodes.Status202Accepted),
            ErrorReportStoreStatus.Unavailable => Problem(
                StatusCodes.Status503ServiceUnavailable,
                "store_unavailable",
                "O recebimento de relatórios não está disponível."),
            _ => Problem(StatusCodes.Status500InternalServerError, "report_rejected", "Não foi possível receber o relatório.")
        };
    }

    private static bool IsValidErrorReport(ErrorReport report)
    {
        var now = TimeProvider.System.GetUtcNow();
        return !string.IsNullOrWhiteSpace(report.Version) && report.Version.Length <= 64 &&
            !string.IsNullOrWhiteSpace(report.WindowsBuild) && report.WindowsBuild.Length <= 64 &&
            !string.IsNullOrWhiteSpace(report.Type) && report.Type.Length <= 256 &&
            !string.IsNullOrWhiteSpace(report.Message) && report.Message.Length <= 4_096 &&
            report.Stack is { Length: <= 30 } && report.Stack.All(line => !string.IsNullOrWhiteSpace(line) && line.Length <= 4_096) &&
            report.When != default && report.When <= now + TimeSpan.FromMinutes(5) && report.When >= now - TimeSpan.FromDays(365);
    }

    private static ErrorReport RedactErrorReport(ErrorReport report, string pcName)
    {
        var privateValues = new[] { pcName };
        return report with
        {
            Version = RunReportPrivacyRedactor.RedactText(report.Version, "[redigido]", privateValues),
            WindowsBuild = RunReportPrivacyRedactor.RedactText(report.WindowsBuild, "[redigido]", privateValues),
            Type = RunReportPrivacyRedactor.RedactText(report.Type, "[redigido]", privateValues),
            Message = RunReportPrivacyRedactor.RedactText(report.Message, "[redigido]", privateValues),
            Stack = report.Stack.Select(line => RunReportPrivacyRedactor.RedactText(line, "[redigido]", privateValues)).ToArray()
        };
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
