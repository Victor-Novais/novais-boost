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

        using var duplicateAdminOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "create", "--email", "admin@example.invalid"], "Development", _connectionString, TotpEncryptionKey, duplicateAdminOutput));
        Assert.Contains("Já existe um administrador", duplicateAdminOutput.ToString(), StringComparison.Ordinal);

        using var invalidAdminOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "create", "--email", "invalido"], "Development", _connectionString, TotpEncryptionKey, invalidAdminOutput));
        Assert.Contains("Informe um e-mail válido", invalidAdminOutput.ToString(), StringComparison.Ordinal);

        using var invalidResetOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "reset-totp", "--email", "invalido"], "Development", _connectionString, TotpEncryptionKey, invalidResetOutput));
        Assert.Contains("Informe um e-mail válido", invalidResetOutput.ToString(), StringComparison.Ordinal);

        using var missingAdminOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "reset-totp", "--email", "missing@example.invalid"], "Development", _connectionString, TotpEncryptionKey, missingAdminOutput));
        Assert.Contains("Administrador não encontrado", missingAdminOutput.ToString(), StringComparison.Ordinal);

        using var invalidPasswordResetOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "reset-password", "--email", "invalido"], "Development", _connectionString, TotpEncryptionKey,
            invalidPasswordResetOutput));
        Assert.Contains("Informe um e-mail válido", invalidPasswordResetOutput.ToString(), StringComparison.Ordinal);

        using var missingPasswordResetOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["admin", "reset-password", "--email", "missing@example.invalid"], "Development", _connectionString,
            TotpEncryptionKey, missingPasswordResetOutput));
        Assert.Contains("Administrador não encontrado", missingPasswordResetOutput.ToString(), StringComparison.Ordinal);

        var now = DateTimeOffset.UtcNow;
        var session = new AdminAuthSessionRecord
        {
            Id = Guid.NewGuid(),
            AdminId = admin.Id,
            TokenHash = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)),
            CreatedAt = now,
            ExpiresAt = now.AddHours(8)
        };
        var challenge = new AdminLoginChallengeRecord
        {
            Id = Guid.NewGuid(),
            AdminId = admin.Id,
            TokenHash = Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(32)),
            ExpiresAt = now.AddMinutes(5)
        };
        adminDb.AdminAuthSessions.Add(session);
        adminDb.AdminLoginChallenges.Add(challenge);
        await adminDb.SaveChangesAsync();

        using var resetPasswordOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["admin", "reset-password", "--email", "admin@example.invalid"], "Development", _connectionString,
            TotpEncryptionKey, resetPasswordOutput));
        var replacementPassword = resetPasswordOutput.ToString().Split(Environment.NewLine)
            .Single(line => line.StartsWith("Nova senha (guarde agora): ", StringComparison.Ordinal))
            .Split(": ", 2)[1];
        adminDb.ChangeTracker.Clear();
        var resetPasswordAdmin = await adminDb.AdminUsers.SingleAsync();
        Assert.False(await AdminPasswordHasher.VerifyAsync(password, resetPasswordAdmin.PasswordHash));
        Assert.True(await AdminPasswordHasher.VerifyAsync(replacementPassword, resetPasswordAdmin.PasswordHash));
        Assert.NotNull((await adminDb.AdminAuthSessions.SingleAsync()).RevokedAt);
        Assert.NotNull((await adminDb.AdminLoginChallenges.SingleAsync()).ConsumedAt);
        Assert.Contains(await adminDb.AuditLog.Select(row => row.Action).ToArrayAsync(), action => action == "admin.reset_password");

        using var resetOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["admin", "reset-totp", "--email", "admin@example.invalid"], "Development", _connectionString, TotpEncryptionKey, resetOutput));
        Assert.Contains("Novo TOTP", resetOutput.ToString(), StringComparison.Ordinal);
        adminDb.ChangeTracker.Clear();
        var resetAdmin = await adminDb.AdminUsers.SingleAsync();
        Assert.NotEqual(initialTotpCiphertext, resetAdmin.TotpSecretEnc);

        using var betaOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["beta-code", "create", "--label", "beta-test"], "Development", _connectionString, TotpEncryptionKey, betaOutput));
        var code = betaOutput.ToString().Split("copie agora: ", StringSplitOptions.None)[1].Trim();
        Assert.Matches("^[A-Za-z0-9_-]{43}$", code);
        var betaCode = await adminDb.BetaCodes.SingleAsync();
        Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(code))), betaCode.CodeHash);

        using var emptyBetaLabelOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["beta-code", "create", "--label", "  "], "Development", _connectionString, TotpEncryptionKey, emptyBetaLabelOutput));
        Assert.Contains("entre 1 e 100 caracteres", emptyBetaLabelOutput.ToString(), StringComparison.Ordinal);

        using var longBetaLabelOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["beta-code", "create", "--label", new string('a', 101)], "Development", _connectionString, TotpEncryptionKey, longBetaLabelOutput));
        Assert.Contains("entre 1 e 100 caracteres", longBetaLabelOutput.ToString(), StringComparison.Ordinal);

        using var seedOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["seed-demo"], "Development", _connectionString, TotpEncryptionKey, seedOutput));
        Assert.Contains("Dados sintéticos", seedOutput.ToString(), StringComparison.Ordinal);
        Assert.Single(await adminDb.Runs.ToListAsync());

        using var repeatedSeedOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(["seed-demo"], "Development", _connectionString, TotpEncryptionKey, repeatedSeedOutput));
        Assert.Contains("já existe", repeatedSeedOutput.ToString(), StringComparison.Ordinal);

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

        using var invalidSinceOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["reprocess", "--since", "ontem"], "Development", _connectionString, TotpEncryptionKey, invalidSinceOutput));
        Assert.Contains("--since deve ser uma data ISO 8601", invalidSinceOutput.ToString(), StringComparison.Ordinal);

        using var validSinceOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["reprocess", "--since", "2025-01-01T00:00:00Z"], "Development", _connectionString, TotpEncryptionKey, validSinceOutput));
        Assert.Contains("Reprocessados: 0", validSinceOutput.ToString(), StringComparison.Ordinal);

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

    [Fact]
    public async Task CliStartsAndStopsSessionsAndTracksBackupOutcome()
    {
        using var emptyLabelOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["session", "start", "--label", "  "], "Development", _connectionString, TotpEncryptionKey, emptyLabelOutput));
        Assert.Contains("entre 1 e 100 caracteres", emptyLabelOutput.ToString(), StringComparison.Ordinal);

        using var longLabelOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["session", "start", "--label", new string('x', 101)], "Development", _connectionString, TotpEncryptionKey, longLabelOutput));
        Assert.Contains("entre 1 e 100 caracteres", longLabelOutput.ToString(), StringComparison.Ordinal);

        using var missingStopOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["session", "stop"], "Development", _connectionString, TotpEncryptionKey, missingStopOutput));
        Assert.Contains("Não há sessão de teste ativa", missingStopOutput.ToString(), StringComparison.Ordinal);

        using var startOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["session", "start", "--label", "beta smoke"], "Development", _connectionString, TotpEncryptionKey, startOutput));
        Assert.Contains("Sessão de teste iniciada: beta smoke", startOutput.ToString(), StringComparison.Ordinal);
        var firstSession = await QueryAsync(database => database.ServerSessions.SingleAsync());
        Assert.Equal("beta smoke", firstSession.Label);
        Assert.Null(firstSession.StoppedAt);
        Assert.False(firstSession.BackupOk);

        using var duplicateStartOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["session", "start"], "Development", _connectionString, TotpEncryptionKey, duplicateStartOutput));
        Assert.Contains("Já existe uma sessão de teste ativa", duplicateStartOutput.ToString(), StringComparison.Ordinal);
        Assert.Single(await QueryAsync(database => database.ServerSessions.ToListAsync()));

        using var successfulStopOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["session", "stop", "--backup-ok"], "Development", _connectionString, TotpEncryptionKey, successfulStopOutput));
        Assert.Contains("backup concluído", successfulStopOutput.ToString(), StringComparison.Ordinal);
        var firstStoppedSession = await QueryAsync(database => database.ServerSessions.SingleAsync());
        Assert.NotNull(firstStoppedSession.StoppedAt);
        Assert.True(firstStoppedSession.BackupOk);

        using var secondStartOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["session", "start"], "Development", _connectionString, TotpEncryptionKey, secondStartOutput));
        using var unbackedStopOutput = new StringWriter();
        Assert.Equal(0, await ServerCli.RunAsync(
            ["session", "stop"], "Development", _connectionString, TotpEncryptionKey, unbackedStopOutput));
        Assert.Contains("sem backup confirmado", unbackedStopOutput.ToString(), StringComparison.Ordinal);

        using var repeatedStopOutput = new StringWriter();
        Assert.Equal(2, await ServerCli.RunAsync(
            ["session", "stop"], "Development", _connectionString, TotpEncryptionKey, repeatedStopOutput));
        var backedUpSession = await QueryAsync(database => database.ServerSessions.SingleAsync(row => row.Label == "beta smoke"));
        var unbackedSession = await QueryAsync(database => database.ServerSessions.SingleAsync(row => row.Label == "Sessão de teste"));
        Assert.NotNull(backedUpSession.StoppedAt);
        Assert.True(backedUpSession.BackupOk);
        Assert.NotNull(unbackedSession.StoppedAt);
        Assert.False(unbackedSession.BackupOk);
        var sessionActions = await QueryAsync(database => database.AuditLog
            .Where(row => row.Action.StartsWith("server_session."))
            .Select(row => row.Action)
            .ToListAsync());
        Assert.Equal(4, sessionActions.Count);
        Assert.Equal(2, sessionActions.Count(action => action == "server_session.start"));
        Assert.Equal(2, sessionActions.Count(action => action == "server_session.stop"));
    }

    [Fact]
    public async Task CliSeedsTheRequestedNumberOfDemoRuns()
    {
        using var output = new StringWriter();

        Assert.Equal(0, await ServerCli.RunAsync(
            ["seed-demo", "--count", "2"], "Development", _connectionString, TotpEncryptionKey, output));

        Assert.Contains("2 execuções", output.ToString(), StringComparison.Ordinal);
        await using var database = CreateDatabase();
        Assert.Equal(2, await database.Runs.CountAsync());
        Assert.Equal(2, await database.ReportsRaw.CountAsync());
        Assert.Equal(1, await database.Installations.CountAsync(row => row.Id == Guid.Parse("b45d6078-9eb0-4dbd-a02c-b29ac1a2fa21")));
    }

    private NovaisBoostDbContext CreateDatabase() => new(
        new DbContextOptionsBuilder<NovaisBoostDbContext>().UseNpgsql(_connectionString).Options);

    private async Task<TResult> QueryAsync<TResult>(Func<NovaisBoostDbContext, Task<TResult>> query)
    {
        await using var database = CreateDatabase();
        return await query(database);
    }
}
