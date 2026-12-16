using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class PostgresIngestionTests : IAsyncLifetime
{
    private const string BetaCode = "integration-beta-code";
    private const string PcName = "Integration PC 7";
    private const string Pepper = "0123456789abcdef0123456789abcdef";
    private static readonly Guid InstallationId = Guid.Parse("8a9ec654-1947-477e-a72c-812b7506d26a");
    private static readonly JsonSerializerOptions ReportOptions = CreateReportOptions();
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration(configuration => configuration.AddInMemoryCollection(
                new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Database"] = _postgres.GetConnectionString(),
                    ["Database:MigrateOnStartup"] = "true",
                    ["InstallationTokens:Pepper"] = Pepper
                }));
        });
        _client = _factory.CreateClient();

        using var readiness = await _client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, readiness.StatusCode);
        await using var scope = _factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        database.BetaCodes.Add(new BetaCodeRecord
        {
            Id = Guid.NewGuid(),
            CodeHash = BetaCodeHash.Compute(BetaCode),
            Label = "postgres-integration",
            CreatedAt = DateTimeOffset.UtcNow
        });
        await database.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task RegistrationIngestionProjectionIdempotencyAndDeletionUsePostgresTransactions()
    {
        using var registrationResponse = await _client.PostAsJsonAsync("/v1/installations", new InstallationRequest(
            BetaCode, InstallationId.ToString(), PcName, "1.2.3"));
        var firstToken = await registrationResponse.Content.ReadFromJsonAsync<InstallationResponse>();
        Assert.Equal(HttpStatusCode.Created, registrationResponse.StatusCode);
        Assert.NotNull(firstToken);

        var sampleReport = LoadSampleReport();
        var report = sampleReport with
        {
            Identification = sampleReport.Identification with { InstallationId = InstallationId, PcName = PcName }
        };
        using var firstReportResponse = await PostReportAsync(firstToken.Token, report);
        var firstReport = await firstReportResponse.Content.ReadFromJsonAsync<ReportAcceptedResponse>();
        using var duplicateReportResponse = await PostReportAsync(firstToken.Token, report);
        var duplicateReport = await duplicateReportResponse.Content.ReadFromJsonAsync<ReportAcceptedResponse>();
        Assert.Equal(HttpStatusCode.Accepted, firstReportResponse.StatusCode);
        Assert.Equal(HttpStatusCode.Accepted, duplicateReportResponse.StatusCode);
        Assert.NotNull(firstReport);
        Assert.NotNull(duplicateReport);
        Assert.False(firstReport.Duplicate);
        Assert.True(duplicateReport.Duplicate);
        Assert.Equal(firstReport.RunId, duplicateReport.RunId);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", firstToken.Token);
        using var errorResponse = await _client.PostAsJsonAsync("/v1/errors", new ErrorReport(
            "1.2.3", "26100", "FixtureError", $"Failure on {PcName}", [$"at {PcName}"], DateTimeOffset.UtcNow));
        Assert.Equal(HttpStatusCode.Accepted, errorResponse.StatusCode);

        var communityResult = new CommunityResult(
            "AMD Ryzen 7 7800X3D", "NVIDIA GeForce RTX 4070", 32, 6000, "26100", "2026-12", ["game-mode"],
            "competitive", "CS2", "RealGain", 2.4, 3.2, 0.5, 4.1, "1.2.3");
        using var communityResponse = await _client.PostAsJsonAsync("/v1/community/results", new[] { communityResult });
        Assert.Equal(HttpStatusCode.Accepted, communityResponse.StatusCode);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
            var raw = await database.ReportsRaw.SingleAsync();
            Assert.Equal(firstReport.RunId, (await database.Runs.SingleAsync()).Id);
            Assert.DoesNotContain(PcName, raw.Body, StringComparison.Ordinal);
            Assert.Contains("[redigido]", raw.Body, StringComparison.Ordinal);
            Assert.Equal(2, await database.RunTweaks.CountAsync());
            Assert.NotEmpty(await database.RunProblems.ToListAsync());
            Assert.NotEmpty(await database.RunRepairs.ToListAsync());
            Assert.NotEmpty(await database.RunErrors.ToListAsync());
            Assert.NotEmpty(await database.RunMetrics.ToListAsync());
            var storedError = await database.ErrorReports.SingleAsync();
            Assert.DoesNotContain(PcName, storedError.Body, StringComparison.Ordinal);
            Assert.Single(await database.CommunityResults.ToListAsync());
            var installation = await database.Installations.SingleAsync();
            Assert.Equal("amd/nvidia", installation.HwClass);
            Assert.NotEqual(firstToken.Token, installation.TokenHash);
        }

        using var rotationResponse = await _client.PostAsJsonAsync("/v1/installations", new InstallationRequest(
            BetaCode, InstallationId.ToString(), PcName, "1.2.3"));
        var rotatedToken = await rotationResponse.Content.ReadFromJsonAsync<InstallationResponse>();
        Assert.Equal(HttpStatusCode.OK, rotationResponse.StatusCode);
        Assert.NotNull(rotatedToken);
        Assert.NotEqual(firstToken.Token, rotatedToken.Token);

        using var oldTokenReportResponse = await PostReportAsync(firstToken.Token, report);
        Assert.Equal(HttpStatusCode.Unauthorized, oldTokenReportResponse.StatusCode);

        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", rotatedToken.Token);
        using var deleteResponse = await _client.DeleteAsync("/v1/installations/me");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);
        await using var verifyScope = _factory.Services.CreateAsyncScope();
        var verify = verifyScope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        Assert.Empty(await verify.Installations.ToListAsync());
        Assert.Empty(await verify.ReportsRaw.ToListAsync());
        Assert.Empty(await verify.Runs.ToListAsync());
        Assert.Empty(await verify.ErrorReports.ToListAsync());
        Assert.Empty(await verify.CommunityResults.ToListAsync());
        var audit = await verify.AuditLog.SingleAsync(row => row.Action == "installation.self_delete");
        Assert.Equal("installation.self_delete", audit.Action);
        Assert.Null(audit.Target);
        Assert.DoesNotContain(InstallationId.ToString(), audit.Details, StringComparison.Ordinal);
    }

    private static RunReport LoadSampleReport()
    {
        var json = File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Samples", "alpha.json"));
        return JsonSerializer.Deserialize<RunReport>(json, ReportOptions) ?? throw new InvalidOperationException("Sample report was empty.");
    }

    private static JsonSerializerOptions CreateReportOptions()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new System.Text.Json.Serialization.JsonStringEnumConverter(JsonNamingPolicy.CamelCase));
        return options;
    }

    private async Task<HttpResponseMessage> PostReportAsync(string token, RunReport report)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/reports")
        {
            Content = new StringContent(RunReportJson.Serialize(report), Encoding.UTF8, "application/json")
        };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }
}
