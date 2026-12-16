using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Health;

var builder = WebApplication.CreateBuilder(args);
builder.Services.TryAddSingleton<IDatabaseReadinessProbe, UnconfiguredDatabaseReadinessProbe>();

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

app.Run();

public partial class Program { }
