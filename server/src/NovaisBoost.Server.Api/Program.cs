using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Health;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;
using NovaisBoost.Server.Api.Security;

var builder = WebApplication.CreateBuilder(args);
builder.Services.TryAddSingleton<IDatabaseReadinessProbe, UnconfiguredDatabaseReadinessProbe>();
builder.Services.TryAddSingleton<IInstallationRegistrationStore, UnavailableInstallationRegistrationStore>();
builder.Services.TryAddSingleton<IInstallationDeletionStore, UnavailableInstallationDeletionStore>();
builder.Services.TryAddSingleton<IInstallationTokenStore, UnavailableInstallationTokenStore>();
builder.Services.TryAddSingleton<IInstallationTokenProtector>(_ =>
    new InstallationTokenProtector(builder.Configuration["InstallationTokens:Pepper"]));
builder.Services.TryAddSingleton<IReportIngestionStore, UnavailableReportIngestionStore>();
builder.Services.TryAddSingleton<IErrorReportStore, UnavailableErrorReportStore>();
builder.Services.TryAddSingleton<ICommunityResultsStore, UnavailableCommunityResultsStore>();
builder.Services.TryAddSingleton<IRequestRateLimiter, InMemoryRequestRateLimiter>();
builder.Services.TryAddSingleton(TimeProvider.System);
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));
builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer((document, _, _) =>
    {
        document.Info.Title = "NOVAIS boost Server API";
        document.Info.Version = "v1";
        document.Info.Description = "API de beta para relatórios, erros e resultados coletivos do NOVAIS boost.";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["InstallationBearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Token individual emitido durante o cadastro da instalação."
        };

        return Task.CompletedTask;
    });
    options.AddOperationTransformer((operation, context, _) =>
    {
        var path = context.Description.RelativePath?.TrimStart('/');
        var requiresBearer = (context.Description.HttpMethod, path) switch
        {
            ("POST", "v1/reports" or "v1/errors" or "v1/community/results") => true,
            ("DELETE", "v1/installations/me") => true,
            _ => false
        };

        if (requiresBearer)
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("InstallationBearer", context.Document)] = []
            });
        }

        return Task.CompletedTask;
    });
});

var app = builder.Build();
app.UseMiddleware<ApiRequestGuardMiddleware>();
var version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

app.MapGet("/health", () => Results.Ok(new HealthResponse("ok", version)))
    .AllowAnonymous()
    .WithName("GetHealth")
    .WithSummary("Verifica se a API responde")
    .Produces<HealthResponse>(StatusCodes.Status200OK);

app.MapGet("/health/ready", async (
        IDatabaseReadinessProbe database,
        CancellationToken cancellationToken) =>
    {
        var isDatabaseReady = await database.IsReadyAsync(cancellationToken);
        var response = new ReadinessResponse(
            isDatabaseReady ? "ready" : "not_ready",
            isDatabaseReady ? "connected" : "unavailable");

        return Results.Json(response, statusCode: isDatabaseReady ? StatusCodes.Status200OK : StatusCodes.Status503ServiceUnavailable);
    })
    .AllowAnonymous()
    .WithName("GetReadiness")
    .WithSummary("Verifica a conexão com o banco")
    .Produces<ReadinessResponse>(StatusCodes.Status200OK)
    .Produces<ReadinessResponse>(StatusCodes.Status503ServiceUnavailable);

app.MapInstallationEndpoints();
app.MapReportEndpoints();
app.MapCommunityEndpoints();

app.Run();

public partial class Program { }
