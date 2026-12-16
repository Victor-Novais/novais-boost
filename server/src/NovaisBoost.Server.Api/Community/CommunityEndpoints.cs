using System.Text.Json;
using Microsoft.AspNetCore.Http;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.Api.Community;

public static class CommunityEndpoints
{
    private const int MaximumEvidenceRows = 50_000;
    private const int MaximumSummaryRows = 200_000;

    public static IEndpointRouteBuilder MapCommunityEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/v1/community/results", StoreResultsAsync)
            .AllowAnonymous()
            .WithName("StoreCommunityResults")
            .WithSummary("Recebe resultados coletivos validados")
            .Accepts<IReadOnlyList<CommunityResult>>("application/json")
            .Produces(StatusCodes.Status202Accepted)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status403Forbidden, "application/problem+json")
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge, "application/problem+json")
            .ProducesProblem(StatusCodes.Status429TooManyRequests, "application/problem+json")
            .ProducesProblem(StatusCodes.Status500InternalServerError, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");
        endpoints.MapGet("/v1/community/evidence", GetEvidenceAsync)
            .AllowAnonymous()
            .WithName("GetCommunityEvidence")
            .WithSummary("Consulta evidências coletivas por CPU e GPU")
            .Produces<IReadOnlyList<CommunityEvidence>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");
        endpoints.MapGet("/v1/community/summary", GetSummaryAsync)
            .AllowAnonymous()
            .WithName("GetCommunitySummary")
            .WithSummary("Consulta o resumo coletivo por classe de hardware")
            .Produces<IReadOnlyList<CommunitySummaryResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        return endpoints;
    }

    private static async Task<IResult> StoreResultsAsync(
        HttpContext context,
        JsonElement body,
        IInstallationTokenStore installations,
        IInstallationTokenProtector tokenProtector,
        ICommunityResultsStore store,
        CancellationToken cancellationToken)
    {
        var authentication = await InstallationBearerAuthenticator.AuthenticateAsync(
            context,
            installations,
            tokenProtector,
            cancellationToken);
        var authenticationFailure = AuthenticationFailure(context, authentication.Status);
        if (authenticationFailure is not null)
        {
            return authenticationFailure;
        }

        if (authentication.Installation is null)
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "A base coletiva não está disponível.");
        }

        if (!CommunityResultsLogic.TryParseBatch(body, out var rows))
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "Os resultados coletivos são inválidos.");
        }

        var status = await store.StoreAsync(authentication.Installation.InstallationId, rows, cancellationToken);
        return status switch
        {
            CommunityWriteStatus.Stored => Results.StatusCode(StatusCodes.Status202Accepted),
            CommunityWriteStatus.Unavailable => Problem(
                StatusCodes.Status503ServiceUnavailable,
                "store_unavailable",
                "A base coletiva não está disponível."),
            _ => Problem(StatusCodes.Status500InternalServerError, "community_rejected", "Não foi possível receber os resultados.")
        };
    }

    private static async Task<IResult> GetEvidenceAsync(
        HttpContext context,
        string? cpu,
        string? gpu,
        ICommunityResultsStore store,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(cpu) || cpu.Length > 60 || string.IsNullOrEmpty(gpu) || gpu.Length > 60)
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_schema", "Informe CPU e GPU válidas.");
        }

        var read = await store.GetEvidenceSamplesAsync(cpu, gpu, MaximumEvidenceRows, cancellationToken);
        if (read.Status == CommunityReadStatus.Unavailable)
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "A base coletiva não está disponível.");
        }

        context.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Json(CommunityResultsLogic.Aggregate(read.Samples));
    }

    private static async Task<IResult> GetSummaryAsync(
        HttpContext context,
        ICommunityResultsStore store,
        CancellationToken cancellationToken)
    {
        var read = await store.GetSummarySamplesAsync(MaximumSummaryRows, cancellationToken);
        if (read.Status == CommunityReadStatus.Unavailable)
        {
            return Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "A base coletiva não está disponível.");
        }

        context.Response.Headers.CacheControl = "public, max-age=300";
        return Results.Json(CommunityResultsLogic.Summarize(read.Samples));
    }

    private static IResult? AuthenticationFailure(HttpContext context, InstallationTokenLookupStatus status) => status switch
    {
        InstallationTokenLookupStatus.Active => null,
        InstallationTokenLookupStatus.NotFound => Unauthorized(context),
        InstallationTokenLookupStatus.Revoked => Problem(StatusCodes.Status403Forbidden, "revoked", "A instalação foi revogada."),
        InstallationTokenLookupStatus.Unavailable => Problem(StatusCodes.Status503ServiceUnavailable, "store_unavailable", "A base coletiva não está disponível."),
        _ => Problem(StatusCodes.Status500InternalServerError, "community_rejected", "Não foi possível receber os resultados.")
    };

    private static IResult Unauthorized(HttpContext context)
    {
        context.Response.Headers.WWWAuthenticate = "Bearer";
        return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "É necessário um token de instalação válido.");
    }

    private static IResult Problem(int statusCode, string type, string title) =>
        Results.Problem(
            statusCode: statusCode,
            type: $"https://novais.invalid/problems/{type}",
            title: title);
}
