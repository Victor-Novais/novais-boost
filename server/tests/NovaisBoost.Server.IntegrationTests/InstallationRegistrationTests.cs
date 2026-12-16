using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class InstallationRegistrationTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";

    [Fact]
    public async Task UnknownBetaCodeIsRejectedWithoutEchoingTheCode()
    {
        var store = new FakeInstallationRegistrationStore();
        store.AddBetaCode("valid-code");
        using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/v1/installations", Request("wrong-code"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.EndsWith("/invalid_beta_code", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.DoesNotContain("wrong-code", body.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.Equal(BetaCodeHash.Compute("wrong-code"), store.LastBetaCodeHash);
    }

    [Fact]
    public async Task RevokedBetaCodeIsRejected()
    {
        var store = new FakeInstallationRegistrationStore();
        store.AddBetaCode("revoked-code", revoked: true);
        using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/v1/installations", Request("revoked-code"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith("/revoked", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.Installations);
    }

    [Fact]
    public async Task RepeatedInstallationRegistrationRotatesItsBearerToken()
    {
        var store = new FakeInstallationRegistrationStore();
        store.AddBetaCode("valid-code");
        using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var firstResponse = await client.PostAsJsonAsync("/v1/installations", Request("valid-code"));
        var firstBody = await firstResponse.Content.ReadFromJsonAsync<InstallationResponse>();
        Assert.Equal(HttpStatusCode.Created, firstResponse.StatusCode);
        Assert.NotNull(firstBody);
        Assert.Matches("^[A-Za-z0-9_-]{43}$", firstBody.Token);

        var firstHash = Assert.Single(store.Installations).TokenHash;
        var tokenProtector = new InstallationTokenProtector(Pepper);
        Assert.True(tokenProtector.TryHash(firstBody.Token, out var expectedFirstHash));
        Assert.Equal(expectedFirstHash, firstHash);

        using var repeatedResponse = await client.PostAsJsonAsync("/v1/installations", Request("valid-code"));
        var repeatedBody = await repeatedResponse.Content.ReadFromJsonAsync<InstallationResponse>();
        Assert.Equal(HttpStatusCode.OK, repeatedResponse.StatusCode);
        Assert.NotNull(repeatedBody);
        Assert.NotEqual(firstBody.Token, repeatedBody.Token);
        Assert.Single(store.Installations);
        Assert.True(tokenProtector.TryHash(repeatedBody.Token, out var expectedRepeatedHash));
        Assert.Equal(expectedRepeatedHash, Assert.Single(store.Installations).TokenHash);
        Assert.NotEqual(firstHash, expectedRepeatedHash);
    }

    [Fact]
    public async Task RegistrationFailsClosedWhenTokenPepperIsMissing()
    {
        var store = new FakeInstallationRegistrationStore();
        store.AddBetaCode("valid-code");
        using var factory = CreateFactory(store, pepper: null);
        using var client = factory.CreateClient();

        using var response = await client.PostAsJsonAsync("/v1/installations", Request("valid-code"));
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.EndsWith("/token_service_unavailable", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.Installations);
    }

    private static object Request(string betaCode) => new
    {
        betaCode,
        installationId = "11111111-2222-3333-4444-555555555555",
        pcName = "Teste PC",
        appVersion = "1.2.3"
    };

    private static TestInstallationFactory CreateFactory(FakeInstallationRegistrationStore store, string? pepper = Pepper) =>
        new(store, pepper);

    private sealed class TestInstallationFactory(
        FakeInstallationRegistrationStore store,
        string? pepper) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["InstallationTokens:Pepper"] = pepper
                }));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IInstallationRegistrationStore>();
                services.AddSingleton<IInstallationRegistrationStore>(store);
            });
        }
    }

    private sealed class FakeInstallationRegistrationStore : IInstallationRegistrationStore
    {
        private readonly Dictionary<string, bool> _betaCodes = new(StringComparer.Ordinal);
        private readonly Dictionary<Guid, InstallationRegistration> _installations = [];

        public IReadOnlyCollection<InstallationRegistration> Installations => _installations.Values;

        public string? LastBetaCodeHash { get; private set; }

        public void AddBetaCode(string value, bool revoked = false) => _betaCodes.Add(BetaCodeHash.Compute(value), revoked);

        public ValueTask<InstallationRegistrationResult> RegisterAsync(
            string betaCodeHash,
            InstallationRegistration registration,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastBetaCodeHash = betaCodeHash;

            if (!_betaCodes.TryGetValue(betaCodeHash, out var revoked))
            {
                return ValueTask.FromResult(new InstallationRegistrationResult(InstallationRegistrationStatus.InvalidBetaCode));
            }

            if (revoked)
            {
                return ValueTask.FromResult(new InstallationRegistrationResult(InstallationRegistrationStatus.RevokedBetaCode));
            }

            var existed = _installations.ContainsKey(registration.InstallationId);
            _installations[registration.InstallationId] = registration;
            var status = existed ? InstallationRegistrationStatus.Rotated : InstallationRegistrationStatus.Created;
            return ValueTask.FromResult(new InstallationRegistrationResult(status));
        }
    }
}
