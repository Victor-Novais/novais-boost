using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Health;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;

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
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.CamelCase)));

var app = builder.Build();
var version = typeof(Program).Assembly.GetName().Version?.ToString(3) ?? "0.1.0";

app.MapGet("/health", () => Results.Ok(new HealthResponse("ok", version)))
    .AllowAnonymous()
    .WithName("GetHealth");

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
    .WithName("GetReadiness");

app.MapInstallationEndpoints();
app.MapReportEndpoints();
app.MapCommunityEndpoints();

app.Run();

public partial class Program { }
