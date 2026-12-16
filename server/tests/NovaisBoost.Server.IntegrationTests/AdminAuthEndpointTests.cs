using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using NovaisBoost.Server.Api.Security;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class AdminAuthEndpointTests : IAsyncLifetime
{
    private const string AdminEmail = "operator@example.invalid";
    private const string Password = "A-long-admin-password-with-32-chars";
    private static readonly string[] ExpectedAuditActions = ["admin.login", "admin.logout"];
    private static readonly byte[] TotpKey = Enumerable.Range(1, 32).Select(value => (byte)value).ToArray();
    private static readonly byte[] TotpSecret = Enumerable.Range(11, 20).Select(value => (byte)value).ToArray();
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly MutableTimeProvider _clock = new(new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero));
    private WebApplicationFactory<Program> _factory = null!;
    private HttpClient _client = null!;
    private Guid _adminId;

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
                    ["Admin:TotpEncryptionKey"] = Convert.ToBase64String(TotpKey)
                }));
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(_clock);
            });
        });
        _client = _factory.CreateClient();

        await using var scope = _factory.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        _adminId = Guid.NewGuid();
        database.AdminUsers.Add(new AdminUserRecord
        {
            Id = _adminId,
            Email = AdminEmail,
            PasswordHash = await AdminPasswordHasher.HashAsync(Password),
            TotpSecretEnc = TotpSecretProtector.Protect(TotpSecret, Convert.ToBase64String(TotpKey)),
            FailedAttempts = 0,
            CreatedAt = _clock.GetUtcNow()
        });
        await database.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
        await _postgres.DisposeAsync();
        CryptographicOperations.ZeroMemory(TotpKey);
        CryptographicOperations.ZeroMemory(TotpSecret);
    }

    [Fact]
    public async Task LoginRequiresPasswordAndTotpThenProtectsSessionWithCsrfAndLogout()
    {
        using (var anonymous = await _client.GetAsync("/api/me"))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, anonymous.StatusCode);
            Assert.Equal("application/problem+json", anonymous.Content.Headers.ContentType?.MediaType);
        }

        using (var wrongPassword = await _client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail, password = "wrong-password" }))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        }

        using var challengeResponse = await _client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail.ToUpperInvariant(), password = Password });
        Assert.Equal(HttpStatusCode.OK, challengeResponse.StatusCode);
        var challenge = await challengeResponse.Content.ReadFromJsonAsync<AdminChallengeResponse>();
        Assert.NotNull(challenge);
        Assert.False(challengeResponse.Headers.Contains("Set-Cookie"));

        var invalidCode = AdminTotp.Generate(TotpSecret, _clock.GetUtcNow().ToUnixTimeSeconds() / 30 + 10);
        using (var invalidTotp = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(challenge.ChallengeToken, invalidCode)))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, invalidTotp.StatusCode);
        }

        var currentStep = _clock.GetUtcNow().ToUnixTimeSeconds() / 30;
        for (var attempt = 1; attempt < 3; attempt++)
        {
            using var failedTotp = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
                challenge.ChallengeToken,
                AdminTotp.Generate(TotpSecret, currentStep + 10)));
            Assert.Equal(HttpStatusCode.Unauthorized, failedTotp.StatusCode);
        }

        using (var thresholdTotp = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
                   challenge.ChallengeToken,
                   AdminTotp.Generate(TotpSecret, currentStep + 10))))
        {
            Assert.Equal((HttpStatusCode)423, thresholdTotp.StatusCode);
        }

        using (var lockedTotp = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
                   challenge.ChallengeToken,
                   AdminTotp.Generate(TotpSecret, currentStep))))
        {
            Assert.Equal((HttpStatusCode)423, lockedTotp.StatusCode);
            Assert.Equal("900", lockedTotp.Headers.RetryAfter?.Delta?.TotalSeconds.ToString(System.Globalization.CultureInfo.InvariantCulture));
        }

        _clock.Advance(TimeSpan.FromMinutes(16));
        using var secondChallengeResponse = await _client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail, password = Password });
        Assert.Equal(HttpStatusCode.OK, secondChallengeResponse.StatusCode);
        var secondChallenge = await secondChallengeResponse.Content.ReadFromJsonAsync<AdminChallengeResponse>();
        Assert.NotNull(secondChallenge);

        var acceptedStep = _clock.GetUtcNow().ToUnixTimeSeconds() / 30;
        using var totpResponse = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
            secondChallenge.ChallengeToken,
            AdminTotp.Generate(TotpSecret, acceptedStep)));
        Assert.Equal(HttpStatusCode.OK, totpResponse.StatusCode);
        var sessionResponse = await totpResponse.Content.ReadFromJsonAsync<AdminSessionResponse>();
        Assert.NotNull(sessionResponse);
        var setCookie = Assert.Single(totpResponse.Headers.GetValues("Set-Cookie"));
        Assert.Contains("HttpOnly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Secure", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("SameSite=Strict", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Path=/", setCookie, StringComparison.OrdinalIgnoreCase);
        var cookie = setCookie.Split(';', 2)[0];
        var token = cookie[(AdminSessionSecurity.CookieName.Length + 1)..];

        using (var repeatedChallenge = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
                   secondChallenge.ChallengeToken,
                   AdminTotp.Generate(TotpSecret, acceptedStep + 1))))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, repeatedChallenge.StatusCode);
        }

        using (var current = await SendWithCookieAsync(HttpMethod.Get, "/api/me", cookie))
        {
            Assert.Equal(HttpStatusCode.OK, current.StatusCode);
            var identity = await current.Content.ReadFromJsonAsync<AdminIdentityResponse>();
            Assert.NotNull(identity);
            Assert.Equal(AdminEmail, identity.Email);
            Assert.Equal(sessionResponse.CsrfToken, identity.CsrfToken);
        }

        using (var csrfRejected = await SendWithCookieAsync(HttpMethod.Post, "/api/auth/logout", cookie))
        {
            Assert.Equal(HttpStatusCode.Forbidden, csrfRejected.StatusCode);
        }

        using (var logout = await SendWithCookieAsync(HttpMethod.Post, "/api/auth/logout", cookie, sessionResponse.CsrfToken))
        {
            Assert.Equal(HttpStatusCode.NoContent, logout.StatusCode);
        }

        using (var revoked = await SendWithCookieAsync(HttpMethod.Get, "/api/me", cookie))
        {
            Assert.Equal(HttpStatusCode.Unauthorized, revoked.StatusCode);
        }

        using var replayChallengeResponse = await _client.PostAsJsonAsync("/api/auth/login", new { email = AdminEmail, password = Password });
        var replayChallenge = await replayChallengeResponse.Content.ReadFromJsonAsync<AdminChallengeResponse>();
        Assert.NotNull(replayChallenge);
        using var replayedCode = await _client.PostAsJsonAsync("/api/auth/totp", new AdminTotpRequest(
            replayChallenge.ChallengeToken,
            AdminTotp.Generate(TotpSecret, acceptedStep)));
        Assert.Equal(HttpStatusCode.Unauthorized, replayedCode.StatusCode);

        await using var verifyScope = _factory.Services.CreateAsyncScope();
        var verifyDatabase = verifyScope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        var admin = await verifyDatabase.AdminUsers.SingleAsync(row => row.Id == _adminId);
        var savedSession = await verifyDatabase.AdminAuthSessions.SingleAsync();
        var auditActions = await verifyDatabase.AuditLog
            .Where(row => row.Action == "admin.login" || row.Action == "admin.logout")
            .OrderBy(row => row.Action)
            .Select(row => row.Action)
            .ToArrayAsync();
        Assert.Equal(1, admin.FailedAttempts);
        Assert.Equal(acceptedStep, admin.LastTotpStep);
        Assert.Equal(AdminSessionSecurity.HashToken(token), savedSession.TokenHash);
        Assert.NotEqual(token, savedSession.TokenHash);
        Assert.Equal(_clock.GetUtcNow() + TimeSpan.FromHours(8), savedSession.ExpiresAt);
        Assert.NotNull(savedSession.RevokedAt);
        Assert.Equal(ExpectedAuditActions, auditActions);
    }

    private async Task<HttpResponseMessage> SendWithCookieAsync(HttpMethod method, string path, string cookie, string? csrf = null)
    {
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("Cookie", cookie);
        if (csrf is not null)
        {
            request.Headers.Add(AdminSessionSecurity.CsrfHeaderName, csrf);
        }

        return await _client.SendAsync(request);
    }

    private sealed class MutableTimeProvider(DateTimeOffset now) : TimeProvider
    {
        private DateTimeOffset _now = now;

        public override DateTimeOffset GetUtcNow() => _now;

        public void Advance(TimeSpan duration) => _now += duration;
    }
}
