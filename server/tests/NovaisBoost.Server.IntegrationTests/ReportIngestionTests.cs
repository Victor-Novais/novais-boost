using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Cryptography;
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

public sealed class ReportIngestionTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";
    private static readonly Guid InstallationId = Guid.Parse("11111111-2222-3333-4444-555555555555");
    private const string Token = "AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    [Fact]
    public async Task ValidReportIsAcceptedWithServerRunId()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        var report = Report();
        var rawBody = RunReportJson.Serialize(report);
        using var response = await PostReportAsync(client, report);
        var accepted = await response.Content.ReadFromJsonAsync<ReportAcceptedResponse>();

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.NotNull(accepted);
        Assert.NotEqual(Guid.Empty, accepted.RunId);
        Assert.False(accepted.Duplicate);
        Assert.Single(store.StoredReports);
        Assert.Equal(InstallationId, store.LastInstallationId);
        Assert.Equal(
            Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(rawBody))),
            Assert.Single(store.StoredReports).Sha256);
    }

    [Fact]
    public async Task RepeatedReportReturnsSameRunIdAsDuplicate()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        var report = Report();

        using var firstResponse = await PostReportAsync(client, report);
        var first = await firstResponse.Content.ReadFromJsonAsync<ReportAcceptedResponse>();
        using var repeatedResponse = await PostReportAsync(client, report);
        var repeated = await repeatedResponse.Content.ReadFromJsonAsync<ReportAcceptedResponse>();

        Assert.Equal(HttpStatusCode.Accepted, firstResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, repeatedResponse.StatusCode);
        Assert.NotNull(first);
        Assert.NotNull(repeated);
        Assert.False(first.Duplicate);
        Assert.True(repeated.Duplicate);
        Assert.Equal(first.RunId, repeated.RunId);
        Assert.Single(store.StoredReports);
    }

    [Fact]
    public async Task UnsupportedSchemaIsRejectedWithoutStoringReport()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        using var response = await PostReportAsync(client, Report() with { SchemaVersion = 99 });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.EndsWith("/invalid_schema", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task OversizedReportIsRejectedWithoutStoringReport()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        var oversized = Report() with
        {
            TweakResults = Enumerable.Range(0, 5_000)
                .Select(_ => new RunReportTweakResult(
                    new string('x', 256),
                    new TweakOutcome("tweak", TweakOutcomeStatus.Failed),
                    false))
                .ToArray()
        };

        using var response = await PostReportAsync(client, oversized);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.EndsWith("/payload_too_large", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task DirtyReportIsRedactedBeforeItReachesTheStore()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        var dirty = Report() with
        {
            HardwareAndSystem = Report().HardwareAndSystem with
            {
                Cpu = "CPU Serial Number: CPU-SECRET-7788",
                StorageDevices = [@"C:\Users\alice\Documents\secret.ini"]
            },
            ErrorsAndWarnings = new(
                [new("read", "Contact alice@example.com at 192.168.1.55, MAC 00:11:22:33:44:55")],
                [],
                [])
        };

        using var response = await PostReportAsync(client, dirty);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var savedJson = Assert.Single(store.StoredReports).RedactedJson;
        foreach (var privateValue in new[]
        {
            "Meu PC", "CPU-SECRET-7788", @"C:\Users\alice", "alice@example.com", "192.168.1.55", "00:11:22:33:44:55"
        })
        {
            Assert.DoesNotContain(privateValue, savedJson, StringComparison.OrdinalIgnoreCase);
        }

        Assert.Contains("[redigido]", savedJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task PcNameMatchingProductBrandIsStillRemovedFromRawReport()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "NOVAIS boost");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        var report = Report() with
        {
            Identification = Report().Identification with { PcName = "NOVAIS boost" }
        };

        using var response = await PostReportAsync(client, report);

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        var savedJson = Assert.Single(store.StoredReports).RedactedJson;
        Assert.DoesNotContain("NOVAIS boost", savedJson, StringComparison.Ordinal);
        Assert.Contains("\"pcName\": \"[redigido]\"", savedJson, StringComparison.Ordinal);
    }

    [Fact]
    public async Task MissingConsentIsRejectedWithoutStoringReport()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        var report = Report() with { Consent = Report().Consent with { UserConsentGiven = false } };

        using var response = await PostReportAsync(client, report);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.EndsWith("/consent_missing", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task TokenForAnotherInstallationCannotSubmitReport()
    {
        var otherInstallationId = Guid.Parse("aaaaaaaa-bbbb-cccc-dddd-eeeeeeeeeeee");
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        using var response = await PostReportAsync(
            client,
            Report() with
            {
                Identification = Report().Identification with { InstallationId = otherInstallationId }
            });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.EndsWith("/unauthorized", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task PcNameMustMatchTheAuthenticatedInstallation()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC");
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        using var response = await PostReportAsync(
            client,
            Report() with { Identification = Report().Identification with { PcName = "Outro PC" } });
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.EndsWith("/pc_name_mismatch", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task InvalidBearerTokenIsRejected()
    {
        var store = new FakeReportIngestionStore();
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");

        using var response = await PostReportAsync(client, Report());

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("Bearer", response.Headers.WwwAuthenticate.Single().Scheme);
        Assert.Empty(store.StoredReports);
    }

    [Fact]
    public async Task RevokedInstallationTokenIsRejected()
    {
        var store = new FakeReportIngestionStore();
        store.AddInstallation(Token, InstallationId, "Meu PC", revoked: true);
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        using var response = await PostReportAsync(client, Report());
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.EndsWith("/revoked", body.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredReports);
    }

    private static HttpClient CreateClient(TestReportFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return client;
    }

    private static Task<HttpResponseMessage> PostReportAsync(HttpClient client, RunReport report) =>
        client.PostAsync(
            "/v1/reports",
            new StringContent(RunReportJson.Serialize(report), Encoding.UTF8, "application/json"));

    private static TestReportFactory CreateFactory(FakeReportIngestionStore store) => new(store);

    private static RunReport Report() => new()
    {
        Identification = new("Meu PC", InstallationId, "1.2.3", DateTimeOffset.UtcNow.AddMinutes(-1),
            TimeSpan.FromSeconds(30), RunReportMode.Simulation, TweakLevel.Safe, null, null),
        HardwareAndSystem = new("CPU", [], null, null, null, null, [], [], null, null,
            null, null, null, null, []),
        DiagnosisBefore = Diagnosis(),
        Plan = new([], []),
        Protection = new(null, null, null, null),
        TweakResults = [],
        Repairs = new([]),
        DiagnosisAfter = Diagnosis(),
        Measurement = new("Not measured"),
        ErrorsAndWarnings = new([], [], []),
        TesterOpinion = new(null, null),
        Consent = new(true, ["report"], DateTimeOffset.UtcNow, null)
    };

    private static RunReportDiagnosis Diagnosis() => new(null, [], [], [], [], []);

    private sealed class TestReportFactory(FakeReportIngestionStore store) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["InstallationTokens:Pepper"] = Pepper }));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IInstallationTokenStore>();
                services.RemoveAll<IReportIngestionStore>();
                services.RemoveAll<IInstallationRiskStore>();
                services.AddSingleton<IInstallationTokenStore>(store);
                services.AddSingleton<IReportIngestionStore>(store);
                services.AddSingleton<IInstallationRiskStore, FakeInstallationRiskStore>();
            });
        }
    }

    private sealed class FakeReportIngestionStore : IReportIngestionStore, IInstallationTokenStore
    {
        private readonly Dictionary<string, InstallationTokenLookup> _installations = new(StringComparer.Ordinal);
        private readonly Dictionary<string, StoredReportResult> _reports = new(StringComparer.Ordinal);

        public IReadOnlyCollection<(string Sha256, string RedactedJson)> StoredReports => _storedReports;

        private readonly List<(string Sha256, string RedactedJson)> _storedReports = [];

        public Guid? LastInstallationId { get; private set; }

        public void AddInstallation(string token, Guid installationId, string pcName, bool revoked = false)
        {
            var protector = new InstallationTokenProtector(Pepper);
            Assert.True(protector.TryHash(token, out var tokenHash));
            _installations.Add(tokenHash, new InstallationTokenLookup(
                revoked ? InstallationTokenLookupStatus.Revoked : InstallationTokenLookupStatus.Active,
                new InstallationTokenIdentity(installationId, pcName)));
        }

        public ValueTask<InstallationTokenLookup> FindByTokenHashAsync(
            string tokenHash,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(_installations.TryGetValue(tokenHash, out var installation)
                ? installation
                : new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound));
        }

        public ValueTask<StoredReportResult> StoreAsync(
            Guid installationId,
            int schemaVersion,
            string sha256,
            string redactedJson,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastInstallationId = installationId;

            if (_reports.TryGetValue(sha256, out var existing))
            {
                return ValueTask.FromResult(existing with { Status = StoredReportStatus.Duplicate });
            }

            var accepted = new StoredReportResult(StoredReportStatus.Accepted, Guid.NewGuid());
            _reports.Add(sha256, accepted);
            _storedReports.Add((sha256, redactedJson));
            return ValueTask.FromResult(accepted);
        }
    }
}
