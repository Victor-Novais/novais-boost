using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class ApiRequestGuardTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";

    [Fact]
    public async Task InstallationRequestsAreLimitedByTheCloudflareClientAddress()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.50");

        for (var index = 0; index < 10; index++)
        {
            using var response = await client.PostAsJsonAsync("/v1/installations", ValidInstallationRequest());
            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync("/V1/INSTALLATIONS/", ValidInstallationRequest());
        using var body = JsonDocument.Parse(await limited.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("/rate_limited", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.True(limited.Headers.RetryAfter?.Delta is { } retryAfter && retryAfter > TimeSpan.Zero);
    }

    [Fact]
    public async Task RequestBodyLimitIsOneMiBAndMalformedJsonUsesProblemDetails()
    {
        using var factory = CreateFactory();
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.51");

        using var atLimit = await client.PostAsync(
            "/v1/installations",
            new StringContent(new string(' ', 1_048_576), Encoding.UTF8, "application/json"));
        using var atLimitBody = JsonDocument.Parse(await atLimit.Content.ReadAsStringAsync());
        using var oversized = await client.PostAsync(
            "/v1/installations",
            new StringContent(new string(' ', 1_048_577), Encoding.UTF8, "application/json"));
        using var oversizedBody = JsonDocument.Parse(await oversized.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, atLimit.StatusCode);
        Assert.Equal("application/problem+json", atLimit.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("/invalid_schema", atLimitBody.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, oversized.StatusCode);
        Assert.Equal("application/problem+json", oversized.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("/payload_too_large", oversizedBody.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
    }

    private static object ValidInstallationRequest() => new
    {
        betaCode = "unknown-test-code",
        installationId = "55555555-6666-7777-8888-999999999999",
        pcName = "Meu PC",
        appVersion = "1.2.3"
    };

    private static TestGuardFactory CreateFactory() => new();

    private sealed class TestGuardFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["InstallationTokens:Pepper"] = Pepper }));
        }
    }
}
