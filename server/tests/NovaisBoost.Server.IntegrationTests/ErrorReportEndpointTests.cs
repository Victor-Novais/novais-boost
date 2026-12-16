using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class ErrorReportEndpointTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";
    private const string Token = "BBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBBB";
    private static readonly Guid InstallationId = Guid.Parse("22222222-3333-4444-5555-666666666666");

    [Fact]
    public async Task ErrorReportIsRedactedAndAcceptedForAuthenticatedInstallation()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.9");
        var report = ErrorReport() with
        {
            Message = "ALICE-DESKTOP failed at C:\\Users\\alice\\secret.txt; alice@example.com 192.168.1.50",
            Stack = ["Serial Number: CPU-SECRET-5544 at C:\\Users\\alice\\src\\File.cs:line 1"]
        };

        using var response = await client.PostAsJsonAsync("/v1/errors", report);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(InstallationId, errorStore.InstallationId);
        Assert.NotNull(errorStore.Report);
        Assert.NotNull(errorStore.RedactedJson);
        Assert.NotEqual(default, errorStore.ReceivedAt);
        Assert.DoesNotContain("203.0.113.9", JsonSerializer.Serialize(new
        {
            errorStore.InstallationId,
            errorStore.Report,
            errorStore.RedactedJson
        }), StringComparison.Ordinal);
        foreach (var privateValue in new[]
        {
            "ALICE-DESKTOP", @"C:\Users\alice", "alice@example.com", "192.168.1.50", "CPU-SECRET-5544"
        })
        {
            Assert.DoesNotContain(privateValue, errorStore.RedactedJson, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("[redigido]", errorStore.RedactedJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ErrorReportRequiresAnInstallationBearer()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/v1/errors", ErrorReport());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.EndsWith("/unauthorized", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Null(errorStore.Report);
    }

    [Fact]
    public async Task InvalidErrorReportIsRejected()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = CreateClient(factory);

        using var response = await client.PostAsJsonAsync(
            "/v1/errors",
            ErrorReport() with { Message = new string('x', 4_097) });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.EndsWith("/invalid_schema", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Null(errorStore.Report);
    }

    [Fact]
    public async Task MalformedErrorJsonUsesProblemDetailsWithoutLeakingParserText()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = CreateClient(factory);

        using var response = await client.PostAsync(
            "/v1/errors",
            new StringContent("{", Encoding.UTF8, "application/json"));
        var responseText = await response.Content.ReadAsStringAsync();
        using var body = JsonDocument.Parse(responseText);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("/invalid_schema", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("JsonException", responseText, StringComparison.Ordinal);
        Assert.Null(errorStore.Report);
    }

    [Fact]
    public async Task RevokedErrorReportTokenIsRejected()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Revoked);
        using var client = CreateClient(factory);

        using var response = await client.PostAsJsonAsync("/v1/errors", ErrorReport());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith("/revoked", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Null(errorStore.Report);
    }

    [Fact]
    public async Task ErrorStoreUnavailableFailsClosed()
    {
        var errorStore = new FakeErrorReportStore { Status = ErrorReportStoreStatus.Unavailable };
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = CreateClient(factory);

        using var response = await client.PostAsJsonAsync("/v1/errors", ErrorReport());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.EndsWith("/store_unavailable", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ErrorSendsAreLimitedPerInstallationAndReturnProblemDetails()
    {
        var errorStore = new FakeErrorReportStore();
        using var factory = CreateFactory(errorStore, InstallationTokenLookupStatus.Active);
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.10");

        for (var index = 0; index < 30; index++)
        {
            using var accepted = await client.PostAsJsonAsync("/v1/errors", ErrorReport());
            Assert.Equal(HttpStatusCode.Accepted, accepted.StatusCode);
        }

        using var limited = await client.PostAsJsonAsync("/V1/ERRORS/", ErrorReport());
        using var body = JsonDocument.Parse(await limited.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
        Assert.Equal("application/problem+json", limited.Content.Headers.ContentType?.MediaType);
        Assert.EndsWith("/rate_limited", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.NotNull(limited.Headers.RetryAfter?.Delta);
    }

    private static ErrorReport ErrorReport() => new(
        "1.2.3",
        "26200",
        "System.InvalidOperationException",
        "Example failure.",
        ["at NovaisBoost.Core.Run()"],
        DateTimeOffset.UtcNow);

    private static HttpClient CreateClient(TestErrorFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return client;
    }

    private static TestErrorFactory CreateFactory(FakeErrorReportStore store, InstallationTokenLookupStatus lookupStatus) =>
        new(store, lookupStatus);

    private sealed class TestErrorFactory(
        FakeErrorReportStore errorStore,
        InstallationTokenLookupStatus lookupStatus) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["InstallationTokens:Pepper"] = Pepper }));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IInstallationTokenStore>();
                services.AddSingleton<IInstallationTokenStore>(new FakeInstallationTokenStore(lookupStatus));
                services.RemoveAll<IErrorReportStore>();
                services.AddSingleton<IErrorReportStore>(errorStore);
                services.RemoveAll<IInstallationRiskStore>();
                services.AddSingleton<IInstallationRiskStore, FakeInstallationRiskStore>();
            });
        }
    }

    private sealed class FakeInstallationTokenStore(InstallationTokenLookupStatus status) : IInstallationTokenStore
    {
        public ValueTask<InstallationTokenLookup> FindByTokenHashAsync(
            string tokenHash,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var protector = new InstallationTokenProtector(Pepper);
            Assert.True(protector.TryHash(Token, out var expectedHash));
            if (!StringComparer.Ordinal.Equals(expectedHash, tokenHash))
            {
                return ValueTask.FromResult(new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound));
            }

            var installation = status is InstallationTokenLookupStatus.Active or InstallationTokenLookupStatus.Revoked
                ? new InstallationTokenIdentity(InstallationId, "ALICE-DESKTOP")
                : null;
            return ValueTask.FromResult(new InstallationTokenLookup(status, installation));
        }
    }

    private sealed class FakeErrorReportStore : IErrorReportStore
    {
        public ErrorReportStoreStatus Status { get; init; } = ErrorReportStoreStatus.Stored;

        public Guid? InstallationId { get; private set; }

        public ErrorReport? Report { get; private set; }

        public string? RedactedJson { get; private set; }

        public DateTimeOffset ReceivedAt { get; private set; }

        public ValueTask<ErrorReportStoreStatus> StoreAsync(
            Guid installationId,
            ErrorReport report,
            string redactedJson,
            DateTimeOffset receivedAt,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            InstallationId = installationId;
            Report = report;
            RedactedJson = redactedJson;
            ReceivedAt = receivedAt;
            return ValueTask.FromResult(Status);
        }
    }
}
