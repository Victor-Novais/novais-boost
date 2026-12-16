using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Core;
using NovaisBoost.Server.Cli;
using NovaisBoost.Server.Data;
using Testcontainers.PostgreSql;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class ServerCliPostgresTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly byte[] _totpEncryptionKey = RandomNumberGenerator.GetBytes(32);
    private string _connectionString = string.Empty;
    private string TotpEncryptionKey => Convert.ToBase64String(_totpEncryptionKey);

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
        _connectionString = _postgres.GetConnectionString();
    }

    public async Task DisposeAsync()
    {
        CryptographicOperations.ZeroMemory(_totpEncryptionKey);
        await _postgres.DisposeAsync();
    }

    [Fact]
    public async Task CliCreatesAdminCodeDemoDataReprocessesAndExportsAudit()
    {
        using var productionOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(["seed-demo"], "Production", null, null, productionOutput));
        Assert.Contains("recusado em Production", productionOutput.ToString(), StringComparison.Ordinal);

        using var adminOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["admin", "create", "--email", "admin@example.invalid"], "Development", _connectionString, TotpEncryptionKey, adminOutput));
        var password = adminOutput.ToString().Split(Environment.NewLine)
            .Single(line => line.StartsWith("Senha inicial (copie agora): ", StringComparison.Ordinal))
            .Split(": ", 2)[1];
        using var adminDb = CreateDatabase();
        var admin = await adminDb.AdminUsers.SingleAsync();
        Assert.True(await AdminPasswordHasher.VerifyAsync(password, admin.PasswordHash));
        Assert.StartsWith("v1.", admin.TotpSecretEnc, StringComparison.Ordinal);
        Assert.Equal(20, TotpSecretProtector.Unprotect(admin.TotpSecretEnc!, TotpEncryptionKey).Length);
        var initialTotpCiphertext = admin.TotpSecretEnc;
        adminDb.ChangeTracker.Clear();

        using var resetOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["admin", "reset-totp", "--email", "admin@example.invalid"], "Development", _connectionString, TotpEncryptionKey, resetOutput));
        Assert.Contains("Novo TOTP", resetOutput.ToString(), StringComparison.Ordinal);
        var resetAdmin = await adminDb.AdminUsers.SingleAsync();
        Assert.NotEqual(initialTotpCiphertext, resetAdmin.TotpSecretEnc);

        using var betaOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["beta-code", "create", "--label", "beta-test"], "Development", _connectionString, TotpEncryptionKey, betaOutput));
        var code = betaOutput.ToString().Split("copie agora: ", StringSplitOptions.None)[1].Trim();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", code);
        var betaCode = await adminDb.BetaCodes.SingleAsync();
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code))), betaCode.CodeHash);

        using var seedOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["seed-demo"], "Development", _connectionString, TotpEncryptionKey, seedOutput));
        Assert.Contains("Dados sintéticos", seedOutput.ToString(), StringComparison.Ordinal);
        Assert.Single(await adminDb.Runs.ToListAsync());

        var report = DemoReportFactory.Create(Guid.Parse("b45d6078-9eb0-4dbd-a02c-b29ac1a2fa21"), DateTimeOffset.UtcNow);
        var json = RunReportJson.Serialize(report);
        adminDb.ReportsRaw.Add(new RawReportRecord
        {
            Id = Guid.NewGuid(),
            InstallationId = report.Identification.InstallationId!.Value,
            ReceivedAt = DateTimeOffset.UtcNow,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes("unprojected-test"))),
            SchemaVersion = report.SchemaVersion,
            Body = json
        });
        await adminDb.SaveChangesAsync();
        adminDb.ChangeTracker.Clear();

        using var reprocessOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["reprocess"], "Development", _connectionString, TotpEncryptionKey, reprocessOutput));
        Assert.Contains("Reprocessados: 1", reprocessOutput.ToString(), StringComparison.Ordinal);
        Assert.Equal(2, await adminDb.Runs.CountAsync());

        using var retentionOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["retention", "run"], "Development", _connectionString, TotpEncryptionKey, retentionOutput));
        Assert.Contains("Retenção de 12 meses", retentionOutput.ToString(), StringComparison.Ordinal);

        using var auditOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["export", "audit"], "Development", _connectionString, TotpEncryptionKey, auditOutput));
        Assert.Contains("admin.create", auditOutput.ToString(), StringComparison.Ordinal);
        Assert.Contains("beta_code.create", auditOutput.ToString(), StringComparison.Ordinal);
        Assert.Contains("reports.reprocess", auditOutput.ToString(), StringComparison.Ordinal);
        Assert.Contains("seed_demo", auditOutput.ToString(), StringComparison.Ordinal);
    }

    private NovaisBoostDbContext CreateDatabase() => new(
        new DbContextOptionsBuilder<NovaisBoostDbContext>().UseNpgsql(_connectionString).Options);
}
