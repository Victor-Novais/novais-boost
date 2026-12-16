using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class InstallationDeletionTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";
    private const string Token = "DDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDDD";
    private static readonly Guid InstallationId = Guid.Parse("44444444-5555-6666-7777-888888888888");
    private static readonly Guid OtherInstallationId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");

    [Fact]
    public async Task DeleteRemovesEveryInstallationDataSetAndWritesOnlyAnAuditAction()
    {
        var backend = new FakeInstallationBackend();
        backend.AddInstallation(Token, InstallationId, "Meu PC");
        backend.AddInstallation("EEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEEE", OtherInstallationId, "Outro PC");
        using var factory = CreateFactory(backend);
        using var client = CreateClient(factory);

        using var response = await client.DeleteAsync("/v1/installations/me");

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.Empty(await response.Content.ReadAsByteArrayAsync());
        Assert.DoesNotContain(InstallationId, backend.InstallationData.Keys);
        Assert.Contains(OtherInstallationId, backend.InstallationData.Keys);
        var protector = new InstallationTokenProtector(Pepper);
        Assert.True(protector.TryHash(Token, out var tokenHash));
        Assert.Equal(InstallationTokenLookupStatus.NotFound,
            (await backend.FindByTokenHashAsync(tokenHash, CancellationToken.None)).Status);
        Assert.Single(backend.AuditEvents);
        Assert.Equal("installation.self_delete", Assert.Single(backend.AuditEvents).Action);
        Assert.DoesNotContain(InstallationId.ToString(), JsonSerializer.Serialize(backend.AuditEvents), StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task DeleteRequiresAnActiveInstallationToken()
    {
        var backend = new FakeInstallationBackend();
        using var factory = CreateFactory(backend);
        using var client = factory.CreateClient();

        using var response = await client.DeleteAsync("/v1/installations/me");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.EndsWith("/unauthorized", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(backend.AuditEvents);
    }

    [Fact]
    public async Task RevokedTokenCannotRequestSelfDeletion()
    {
        var backend = new FakeInstallationBackend();
        backend.AddInstallation(Token, InstallationId, "Meu PC", revoked: true);
        using var factory = CreateFactory(backend);
        using var client = CreateClient(factory);

        using var response = await client.DeleteAsync("/v1/installations/me");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith("/revoked", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Contains(InstallationId, backend.InstallationData.Keys);
        Assert.Empty(backend.AuditEvents);
    }

    [Fact]
    public async Task DeletionStoreUnavailableDoesNotClaimDataWasDeleted()
    {
        var backend = new FakeInstallationBackend { DeletionStatus = InstallationDeletionStatus.Unavailable };
        backend.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(backend);
        using var client = CreateClient(factory);

        using var response = await client.DeleteAsync("/v1/installations/me");
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        Assert.EndsWith("/store_unavailable", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Contains(InstallationId, backend.InstallationData.Keys);
        Assert.Empty(backend.AuditEvents);
    }

    private static TestDeletionFactory CreateFactory(FakeInstallationBackend backend) => new(backend);

    private static HttpClient CreateClient(TestDeletionFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return client;
    }

    private sealed class TestDeletionFactory(FakeInstallationBackend backend) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["InstallationTokens:Pepper"] = Pepper }));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IInstallationTokenStore>();
                services.AddSingleton<IInstallationTokenStore>(backend);
                services.RemoveAll<IInstallationDeletionStore>();
                services.AddSingleton<IInstallationDeletionStore>(backend);
            });
        }
    }

    private sealed class FakeInstallationBackend : IInstallationTokenStore, IInstallationDeletionStore
    {
        private readonly Dictionary<string, (Guid InstallationId, string PcName, bool Revoked)> _tokens = new(StringComparer.Ordinal);

        public InstallationDeletionStatus DeletionStatus { get; init; } = InstallationDeletionStatus.Deleted;

        public Dictionary<Guid, InstallationData> InstallationData { get; } = [];

        public List<AuditEvent> AuditEvents { get; } = [];

        public void AddInstallation(string token, Guid id, string pcName, bool revoked = false)
        {
            var protector = new InstallationTokenProtector(Pepper);
            Assert.True(protector.TryHash(token, out var tokenHash));
            _tokens.Add(tokenHash, (id, pcName, revoked));
            InstallationData.Add(id, new InstallationData(
                [$"report:{id}"], [$"error:{id}"], [$"community:{id}"]));
        }

        public ValueTask<InstallationTokenLookup> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!_tokens.TryGetValue(tokenHash, out var record))
            {
                return ValueTask.FromResult(new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound));
            }

            var status = record.Revoked ? InstallationTokenLookupStatus.Revoked : InstallationTokenLookupStatus.Active;
            return ValueTask.FromResult(new InstallationTokenLookup(status, new(record.InstallationId, record.PcName)));
        }

        public ValueTask<InstallationDeletionStatus> DeleteAllAsync(Guid installationId, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (DeletionStatus == InstallationDeletionStatus.Unavailable)
            {
                return ValueTask.FromResult(DeletionStatus);
            }

            if (!InstallationData.Remove(installationId))
            {
                return ValueTask.FromResult(InstallationDeletionStatus.AlreadyDeleted);
            }

            foreach (var tokenHash in _tokens.Where(pair => pair.Value.InstallationId == installationId).Select(pair => pair.Key).ToArray())
            {
                _tokens.Remove(tokenHash);
            }

            AuditEvents.Add(new AuditEvent("installation.self_delete", "installation"));
            return ValueTask.FromResult(InstallationDeletionStatus.Deleted);
        }
    }

    private sealed record InstallationData(IReadOnlyList<string> Reports, IReadOnlyList<string> Errors, IReadOnlyList<string> CommunityRows);

    private sealed record AuditEvent(string Action, string Target);
}
