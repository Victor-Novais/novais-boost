using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class CommunityEndpointTests
{
    private const string Pepper = "0123456789abcdef0123456789abcdef";
    private const string Token = "CCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCCC";
    private static readonly Guid InstallationId = Guid.Parse("33333333-4444-5555-6666-777777777777");
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    [Fact]
    public async Task ValidCommunityBatchStoresOneAnonymousRowPerDistinctTweak()
    {
        var store = new FakeCommunityResultsStore();
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);
        client.DefaultRequestHeaders.Add("CF-Connecting-IP", "203.0.113.11");
        var result = ValidResult() with { Tweaks = ["power-plan", "game-mode", "power-plan"] };

        using var response = await client.PostAsJsonAsync("/v1/community/results", new[] { result });

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);
        Assert.Equal(["game-mode", "power-plan"], store.StoredRows.Select(row => row.Tweak).Order(StringComparer.Ordinal));
        Assert.Equal(32, Assert.Single(store.StoredRows, row => row.Tweak == "power-plan").RamGb);
        Assert.All(store.StoredInstallationIds, id => Assert.Equal(InstallationId, id));
        Assert.DoesNotContain(InstallationId.ToString(), JsonSerializer.Serialize(store.StoredRows), StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("203.0.113.11", JsonSerializer.Serialize(store.StoredRows), StringComparison.Ordinal);
    }

    [Fact]
    public async Task CommunitySubmissionRequiresBearerAndRejectsUnknownFields()
    {
        var store = new FakeCommunityResultsStore();
        using var factory = CreateFactory(store);
        using var anonymous = factory.CreateClient();
        using var unauthorized = await anonymous.PostAsJsonAsync("/v1/community/results", new[] { ValidResult() });
        using var authenticated = CreateClient(factory);
        var extraField = JsonSerializer.SerializeToNode(ValidResult(), WebJson)!.AsObject();
        extraField["email"] = "private@example.test";
        using var invalid = await authenticated.PostAsync(
            "/v1/community/results",
            new StringContent(new JsonArray(extraField).ToJsonString(WebJson), Encoding.UTF8, "application/json"));
        using var invalidBody = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync());

        Assert.Equal(HttpStatusCode.Unauthorized, unauthorized.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.EndsWith("/invalid_schema", invalidBody.RootElement.GetProperty("type").GetString(), StringComparison.Ordinal);
        Assert.Empty(store.StoredRows);
    }

    [Fact]
    public async Task InvalidCommunityRangesAndReversedIntervalsAreRejected()
    {
        var store = new FakeCommunityResultsStore();
        using var factory = CreateFactory(store);
        using var client = CreateClient(factory);

        var invalidResults = new[]
        {
            ValidResult() with { RamGb = 2_049 },
            ValidResult() with { WindowsBuild = "2620x" },
            ValidResult() with { Tweaks = ["Bad ID"] },
            ValidResult() with { CiLowPercent = 7, CiHighPercent = 6 }
        };

        foreach (var result in invalidResults)
        {
            using var response = await client.PostAsJsonAsync("/v1/community/results", new[] { result });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }

        Assert.Empty(store.StoredRows);
    }

    [Fact]
    public async Task EvidenceNeedsCpuAndGpuAndMatchesWorkerAggregation()
    {
        var store = new FakeCommunityResultsStore();
        store.SeedEvidenceSamples(
            [
                new("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "power-plan", 2, "Worse"),
                new("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "power-plan", 4, "RealGain"),
                new("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "power-plan", 6, "RealGain"),
                new("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "rare-tweak", 10, "RealGain")
            ]);
        using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var invalid = await client.GetAsync("/v1/community/evidence?cpu=AMD");
        using var response = await client.GetAsync(
            "/v1/community/evidence?cpu=AMD%20Ryzen%205%207600X&gpu=NVIDIA%20GeForce%20RTX%204070");
        var evidence = await response.Content.ReadFromJsonAsync<CommunityEvidenceResponse[]>();

        Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
        Assert.Equal("public, max-age=300", response.Headers.CacheControl?.ToString());
        Assert.NotNull(evidence);
        var item = Assert.Single(evidence);
        Assert.Equal("power-plan", item.Tweak);
        Assert.Equal(3, item.Samples);
        Assert.Equal(4, item.OnePercentLowChange);
        Assert.Equal(1.74, item.CiLowPercent);
        Assert.Equal(6.26, item.CiHighPercent);
        Assert.Equal(1, item.Worse);
        Assert.True(store.LastEvidenceRowLimit <= 50_000);
    }

    [Fact]
    public async Task SummaryUsesCoarseClassesHidesRareTweaksAndPreservesProvenRule()
    {
        var store = new FakeCommunityResultsStore();
        store.SeedEvidenceSamples(
            Enumerable.Range(0, 30).Select(_ => new CommunityAggregateSample(
                "AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "proven-tweak", 5, "RealGain"))
                .Concat([new("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "proven-tweak", 5, "Worse")])
                .Concat(Enumerable.Range(0, 3).Select(_ => new CommunityAggregateSample(
                    "AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "other-tweak", 1, "WithinNoise")))
                .Append(new CommunityAggregateSample("Intel Core i5-13400F", "AMD Radeon RX 7800 XT", "rare", 1, "RealGain")));
        using var factory = CreateFactory(store);
        using var client = factory.CreateClient();

        using var response = await client.GetAsync("/v1/community/summary");
        using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var summaries = document.RootElement.EnumerateArray().ToArray();

        Assert.Equal("public, max-age=300", response.Headers.CacheControl?.ToString());
        var amd = Assert.Single(summaries, item => item.GetProperty("class").GetString() == "AMD CPU + NVIDIA GPU");
        Assert.DoesNotContain("Ryzen", document.RootElement.GetRawText(), StringComparison.Ordinal);
        Assert.DoesNotContain("4070", document.RootElement.GetRawText(), StringComparison.Ordinal);
        var tweaks = amd.GetProperty("tweaks").EnumerateArray().ToDictionary(
            item => item.GetProperty("tweak").GetString()!,
            StringComparer.Ordinal);
        Assert.Equal(31, tweaks["proven-tweak"].GetProperty("samples").GetInt32());
        Assert.Equal(1, tweaks["proven-tweak"].GetProperty("worse").GetInt32());
        Assert.False(tweaks["proven-tweak"].GetProperty("proven").GetBoolean());
        Assert.True(tweaks["other-tweak"].GetProperty("proven").GetBoolean() is false);
        Assert.DoesNotContain(summaries, item => item.GetProperty("class").GetString() == "Intel CPU + AMD GPU");
        Assert.True(store.LastSummaryRowLimit <= 200_000);
    }

    [Theory]
    [InlineData("AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", "AMD CPU + NVIDIA GPU")]
    [InlineData("Intel Core i5-13400F", "AMD Radeon RX 7800 XT", "Intel CPU + AMD GPU")]
    [InlineData("Snapdragon X Elite", "Intel Arc A750", "Qualcomm CPU + Intel GPU")]
    [InlineData("desconhecido", "desconhecido", "Outro CPU + Outro GPU")]
    public void HardwareClassMatchesWorkerRules(string cpu, string gpu, string expected) =>
        Assert.Equal(expected, CommunityResultsLogic.HardwareClass(cpu, gpu));

    private static CommunityResult ValidResult() => new(
        "AMD Ryzen 5 7600X", "NVIDIA GeForce RTX 4070", 32, 6_000, "26200", "2026-11",
        ["power-plan"], "Energia", "Counter-Strike 2", "RealGain", 3.2, 4.1, 1.5, 6.8, "1.3.0");

    private static TestCommunityFactory CreateFactory(FakeCommunityResultsStore store) => new(store);

    private static HttpClient CreateClient(TestCommunityFactory factory)
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", Token);
        return client;
    }

    private sealed class TestCommunityFactory(FakeCommunityResultsStore store) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?> { ["InstallationTokens:Pepper"] = Pepper }));

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IInstallationTokenStore>();
                services.AddSingleton<IInstallationTokenStore>(store);
                services.RemoveAll<ICommunityResultsStore>();
                services.AddSingleton<ICommunityResultsStore>(store);
                services.RemoveAll<IInstallationRiskStore>();
                services.AddSingleton<IInstallationRiskStore, FakeInstallationRiskStore>();
            });
        }
    }

    private sealed class FakeCommunityResultsStore : ICommunityResultsStore, IInstallationTokenStore
    {
        private readonly List<CommunityResultRow> _storedRows = [];
        private readonly List<CommunityAggregateSample> _seededSamples = [];

        public IReadOnlyList<CommunityResultRow> StoredRows => _storedRows;

        public List<Guid> StoredInstallationIds { get; } = [];

        public int LastEvidenceRowLimit { get; private set; }

        public int LastSummaryRowLimit { get; private set; }

        public void SeedEvidenceSamples(IEnumerable<CommunityAggregateSample> samples) => _seededSamples.AddRange(samples);

        public ValueTask<InstallationTokenLookup> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var protector = new InstallationTokenProtector(Pepper);
            Assert.True(protector.TryHash(Token, out var expectedHash));
            var lookup = StringComparer.Ordinal.Equals(tokenHash, expectedHash)
                ? new InstallationTokenLookup(InstallationTokenLookupStatus.Active, new(InstallationId, "Meu PC"))
                : new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound);
            return ValueTask.FromResult(lookup);
        }

        public ValueTask<CommunityWriteStatus> StoreAsync(
            Guid installationId,
            IReadOnlyList<CommunityResultRow> rows,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            StoredInstallationIds.Add(installationId);
            _storedRows.AddRange(rows);
            return ValueTask.FromResult(CommunityWriteStatus.Stored);
        }

        public ValueTask<CommunityReadResult> GetEvidenceSamplesAsync(
            string cpu,
            string gpu,
            int maximumRows,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastEvidenceRowLimit = maximumRows;
            var matches = _seededSamples
                .Where(sample => sample.Cpu == cpu && sample.Gpu == gpu)
                .Take(maximumRows)
                .ToArray();
            return ValueTask.FromResult(new CommunityReadResult(CommunityReadStatus.Available, matches));
        }

        public ValueTask<CommunityReadResult> GetSummarySamplesAsync(int maximumRows, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LastSummaryRowLimit = maximumRows;
            return ValueTask.FromResult(new CommunityReadResult(
                CommunityReadStatus.Available,
                _seededSamples.Take(maximumRows).ToArray()));
        }
    }

    private sealed record CommunityEvidenceResponse(
        string Tweak,
        int Samples,
        double OnePercentLowChange,
        double CiLowPercent,
        double CiHighPercent,
        int Worse);
}
