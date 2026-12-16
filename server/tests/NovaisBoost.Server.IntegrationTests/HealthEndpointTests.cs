using System.Net;
using System.Net.Http.Json;
using NovaisBoost.Server.Api.Health;
using Microsoft.AspNetCore.Mvc.Testing;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class HealthEndpointTests(WebApplicationFactory<Program> factory) : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task HealthReturnsStatusAndServerVersion()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health");
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("ok", body.Status);
        Assert.Equal(typeof(Program).Assembly.GetName().Version?.ToString(3), body.Version);
    }

    [Fact]
    public async Task ReadinessReportsDatabaseUnavailableUntilDatabaseServiceIsConfigured()
    {
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/health/ready");
        var body = await response.Content.ReadFromJsonAsync<ReadinessResponse>();

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.NotNull(body);
        Assert.Equal("not_ready", body.Status);
        Assert.Equal("unavailable", body.Db);
    }
}
