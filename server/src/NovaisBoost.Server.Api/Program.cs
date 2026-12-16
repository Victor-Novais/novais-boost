using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OpenApi;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.OpenApi;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Dashboard;
using NovaisBoost.Server.Api.Data;
using NovaisBoost.Server.Api.Health;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;
using NovaisBoost.Server.Api.Security;
using NovaisBoost.Server.Api.Webhooks;
using NovaisBoost.Server.Data;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddDbContext<NovaisBoostDbContext>((services, options) =>
{
    var databaseConnectionString = services.GetRequiredService<IConfiguration>().GetConnectionString("Database");
    if (string.IsNullOrWhiteSpace(databaseConnectionString))
    {
        databaseConnectionString = "Host=127.0.0.1;Port=5432;Database=novais;Username=novais;Password=not-configured;Timeout=2;Command Timeout=2";
    }

    options.UseNpgsql(databaseConnectionString);
});
builder.Services.TryAddScoped<IDatabaseReadinessProbe, PostgresDatabaseReadinessProbe>();
builder.Services.TryAddScoped<IInstallationRegistrationStore, PostgresInstallationRegistrationStore>();
builder.Services.TryAddScoped<IInstallationDeletionStore, PostgresInstallationDeletionStore>();
builder.Services.TryAddScoped<IInstallationTokenStore, PostgresInstallationTokenStore>();
builder.Services.TryAddScoped<IInstallationRiskStore, PostgresInstallationRiskStore>();
builder.Services.TryAddSingleton<IInstallationTokenProtector>(services =>
    new InstallationTokenProtector(services.GetRequiredService<IConfiguration>()["InstallationTokens:Pepper"]));
builder.Services.TryAddScoped<IReportIngestionStore, PostgresReportIngestionStore>();
builder.Services.TryAddScoped<IErrorReportStore, PostgresErrorReportStore>();
builder.Services.TryAddScoped<ICommunityResultsStore, PostgresCommunityResultsStore>();
builder.Services.AddScoped<AlertEvaluator>();
builder.Services.AddSingleton<IAlertEvaluationSignal, AlertEvaluationSignal>();
builder.Services.AddHostedService<AlertEvaluationJob>();
builder.Services.AddHttpClient<WebhookNotifier>(client => client.Timeout = TimeSpan.FromSeconds(5))
    .ConfigurePrimaryHttpMessageHandler(() => new SocketsHttpHandler
    {
        AllowAutoRedirect = false,
        UseCookies = false,
        ConnectTimeout = TimeSpan.FromSeconds(5),
        MaxConnectionsPerServer = 2
    });
builder.Services.AddTransient<IWebhookNotifier>(services => services.GetRequiredService<WebhookNotifier>());
builder.Services.AddSingleton<StatsRefresher>();
builder.Services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<StatsRefresher>());
builder.Services.AddSingleton<RetentionJob>();
builder.Services.AddHostedService(serviceProvider => serviceProvider.GetRequiredService<RetentionJob>());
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
        document.Info.Description = "API beta e painel administrativo do NOVAIS boost. O painel usa sessão TOTP, cookie seguro e proteção CSRF.";
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["InstallationBearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            Description = "Token individual emitido durante o cadastro da instalação."
        };
        document.Components.SecuritySchemes["AdminSession"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.ApiKey,
            In = ParameterLocation.Cookie,
            Name = AdminSessionSecurity.CookieName,
            Description = "Cookie de sessão emitido depois da autenticação com senha e TOTP."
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

        if (path?.StartsWith("api/", StringComparison.Ordinal) == true && path is not ("api/auth/login" or "api/auth/totp"))
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("AdminSession", context.Document)] = []
            });
        }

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
if (builder.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await using var scope = app.Services.CreateAsyncScope();
    await scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>().Database.MigrateAsync();
}

app.UseMiddleware<ApiRequestGuardMiddleware>();
app.UseMiddleware<AdminSessionMiddleware>();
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

if (app.Environment.IsEnvironment("OpenApiTests"))
{
    app.MapOpenApi();
}

app.MapInstallationEndpoints();
app.MapReportEndpoints();
app.MapCommunityEndpoints();
app.MapAdminAuthEndpoints();
app.MapAdminDashboardEndpoints();
app.MapAdminAnalysisEndpoints();

app.Run();

public partial class Program { }
