using System.Globalization;
using System.Net.Mail;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NovaisBoost.Core;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Cli;

public static class ServerCli
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    private static readonly Guid DemoInstallationId = Guid.Parse("b45d6078-9eb0-4dbd-a02c-b29ac1a2fa21");

    public static async Task<int> RunAsync(
        string[] args,
        string environmentName,
        string? connectionString,
        string? totpEncryptionKey,
        TextWriter output,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(args);
        ArgumentNullException.ThrowIfNull(output);
        if (args.Length == 0 || args[0] is "--help" or "-h" or "help")
        {
            await WriteUsageAsync(output);
            return 0;
        }

        if (args[0] == "seed-demo" && string.Equals(environmentName, "Production", StringComparison.OrdinalIgnoreCase))
        {
            await output.WriteLineAsync("seed-demo foi recusado em Production.");
            return 2;
        }

        if (!IsValidCommand(args))
        {
            await WriteUsageAsync(output);
            return 2;
        }

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            await output.WriteLineAsync("ConnectionStrings:Database não está configurada.");
            return 2;
        }

        try
        {
            var options = new DbContextOptionsBuilder<NovaisBoostDbContext>()
                .UseNpgsql(connectionString)
                .Options;
            await using var database = new NovaisBoostDbContext(options);
            await database.Database.MigrateAsync(cancellationToken);

            return args[0] switch
            {
                "admin" when args[1] == "create" => await CreateAdminAsync(database, args[3], totpEncryptionKey, output, cancellationToken),
                "admin" => await ResetTotpAsync(database, args[3], totpEncryptionKey, output, cancellationToken),
                "beta-code" => await CreateBetaCodeAsync(database, args[3], output, cancellationToken),
                "session" when args[1] == "start" => await StartSessionAsync(
                    database, args.Length == 4 ? args[3] : null, output, cancellationToken),
                "session" => await StopSessionAsync(database, args.Length == 3, output, cancellationToken),
                "reprocess" => await ReprocessAsync(database, args, output, cancellationToken),
                "retention" => await RunRetentionAsync(database, output, cancellationToken),
                "export" => await ExportAuditAsync(database, output, cancellationToken),
                "seed-demo" => await SeedDemoAsync(database, output, cancellationToken),
                _ => 2
            };
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            return 130;
        }
        catch (Exception exception)
        {
            await output.WriteLineAsync($"Falha no comando: {exception.GetType().Name}: {exception.Message}");
            return 1;
        }
    }

    private static async Task<int> CreateAdminAsync(
        NovaisBoostDbContext database,
        string emailInput,
        string? totpEncryptionKey,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeEmail(emailInput, out var email))
        {
            await output.WriteLineAsync("Informe um e-mail válido para o administrador.");
            return 2;
        }

        if (await database.AdminUsers.AnyAsync(row => row.Email == email, cancellationToken))
        {
            await output.WriteLineAsync("Já existe um administrador com esse e-mail.");
            return 2;
        }

        var password = GenerateSecret(32);
        var passwordHash = await AdminPasswordHasher.HashAsync(password);
        var totpBytes = RandomNumberGenerator.GetBytes(20);
        try
        {
            var totpSecret = EncodeBase32(totpBytes);
            var encryptedTotp = TotpSecretProtector.Protect(totpBytes, totpEncryptionKey);
            var admin = new AdminUserRecord
            {
                Id = Guid.NewGuid(),
                Email = email,
                PasswordHash = passwordHash,
                TotpSecretEnc = encryptedTotp,
                FailedAttempts = 0,
                CreatedAt = DateTimeOffset.UtcNow
            };
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            database.AdminUsers.Add(admin);
            database.AuditLog.Add(CreateAudit(admin.Id, "admin.create", admin.Id.ToString("D"), "{}"));
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            await output.WriteLineAsync($"Administrador criado: {email}");
            await output.WriteLineAsync($"Senha inicial (copie agora): {password}");
            await output.WriteLineAsync($"TOTP (cadastre agora): {OtpAuthUri(email, totpSecret)}");
            return 0;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(totpBytes);
        }
    }

    private static async Task<int> ResetTotpAsync(
        NovaisBoostDbContext database,
        string emailInput,
        string? totpEncryptionKey,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (!TryNormalizeEmail(emailInput, out var email))
        {
            await output.WriteLineAsync("Informe um e-mail válido para o administrador.");
            return 2;
        }

        var admin = await database.AdminUsers.SingleOrDefaultAsync(row => row.Email == email, cancellationToken);
        if (admin is null)
        {
            await output.WriteLineAsync("Administrador não encontrado.");
            return 2;
        }

        var secretBytes = RandomNumberGenerator.GetBytes(20);
        try
        {
            admin.TotpSecretEnc = TotpSecretProtector.Protect(secretBytes, totpEncryptionKey);
            admin.FailedAttempts = 0;
            admin.LockedUntil = null;
            database.AuditLog.Add(CreateAudit(admin.Id, "admin.reset_totp", admin.Id.ToString("D"), "{}"));
            await database.SaveChangesAsync(cancellationToken);
            await output.WriteLineAsync($"Novo TOTP (cadastre agora): {OtpAuthUri(email, EncodeBase32(secretBytes))}");
            return 0;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secretBytes);
        }
    }

    private static async Task<int> CreateBetaCodeAsync(
        NovaisBoostDbContext database,
        string label,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        label = label.Trim();
        if (label.Length is < 1 or > 100)
        {
            await output.WriteLineAsync("O rótulo do código beta deve ter entre 1 e 100 caracteres.");
            return 2;
        }

        var value = GenerateSecret(32);
        var code = new BetaCodeRecord
        {
            Id = Guid.NewGuid(),
            CodeHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value))),
            Label = label,
            CreatedAt = DateTimeOffset.UtcNow
        };
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        database.BetaCodes.Add(code);
        database.AuditLog.Add(CreateAudit(null, "beta_code.create", code.Id.ToString("D"), JsonSerializer.Serialize(new { label })));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await output.WriteLineAsync($"Código beta criado ({label}); copie agora: {value}");
        return 0;
    }

    private static async Task<int> StartSessionAsync(
        NovaisBoostDbContext database,
        string? labelInput,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var label = labelInput is null ? "Sessão de teste" : labelInput.Trim();
        if (label.Length is < 1 or > 100)
        {
            await output.WriteLineAsync("O rótulo da sessão deve ter entre 1 e 100 caracteres.");
            return 2;
        }

        if (await database.ServerSessions.AnyAsync(row => row.StoppedAt == null, cancellationToken))
        {
            await output.WriteLineAsync("Já existe uma sessão de teste ativa. Encerre-a antes de iniciar outra.");
            return 2;
        }

        var session = new ServerSessionRecord
        {
            Id = Guid.NewGuid(),
            StartedAt = DateTimeOffset.UtcNow,
            Label = label,
            BackupOk = false
        };
        database.ServerSessions.Add(session);
        database.AuditLog.Add(CreateAudit(null, "server_session.start", session.Id.ToString("D"), "{\"started\":true}"));
        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
            { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await output.WriteLineAsync("Já existe uma sessão de teste ativa. Encerre-a antes de iniciar outra.");
            return 2;
        }

        await output.WriteLineAsync($"Sessão de teste iniciada: {label}.");
        return 0;
    }

    private static async Task<int> StopSessionAsync(
        NovaisBoostDbContext database,
        bool backupOk,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var activeSessionId = await database.ServerSessions.AsNoTracking()
            .Where(row => row.StoppedAt == null)
            .OrderByDescending(row => row.StartedAt)
            .Select(row => (Guid?)row.Id)
            .FirstOrDefaultAsync(cancellationToken);
        if (activeSessionId is null)
        {
            await output.WriteLineAsync("Não há sessão de teste ativa para encerrar.");
            return 2;
        }

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var stoppedAt = DateTimeOffset.UtcNow;
        var updated = await database.ServerSessions
            .Where(row => row.Id == activeSessionId.Value && row.StoppedAt == null)
            .ExecuteUpdateAsync(update => update
                .SetProperty(row => row.StoppedAt, stoppedAt)
                .SetProperty(row => row.BackupOk, backupOk), cancellationToken);
        if (updated != 1)
        {
            await transaction.RollbackAsync(cancellationToken);
            await output.WriteLineAsync("A sessão de teste já foi encerrada.");
            return 2;
        }

        database.AuditLog.Add(CreateAudit(null, "server_session.stop", activeSessionId.Value.ToString("D"),
            JsonSerializer.Serialize(new { backupOk })));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await output.WriteLineAsync(backupOk
            ? "Sessão encerrada; backup concluído."
            : "Sessão encerrada sem backup confirmado.");
        return 0;
    }

    private static async Task<int> ReprocessAsync(
        NovaisBoostDbContext database,
        string[] args,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        DateTimeOffset? since = null;
        if (args.Length == 3)
        {
            if (!DateTimeOffset.TryParse(args[2], CultureInfo.InvariantCulture,
                    DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out var parsed))
            {
                await output.WriteLineAsync("--since deve ser uma data ISO 8601.");
                return 2;
            }

            since = parsed;
        }

        var result = await ReportReprocessor.RunAsync(database, since, DateTimeOffset.UtcNow, cancellationToken);
        await output.WriteLineAsync($"Reprocessados: {result.Processed}; já projetados: {result.AlreadyProjected}; inválidos: {result.Failed}.");
        return result.Failed == 0 ? 0 : 1;
    }

    private static async Task<int> RunRetentionAsync(
        NovaisBoostDbContext database,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var result = await RetentionService.RunOnceAsync(database, DateTimeOffset.UtcNow, cancellationToken);
        await output.WriteLineAsync(
            $"Retenção de {result.RetentionMonths} meses: {result.RawReportsDeleted} relatórios, {result.ErrorReportsDeleted} erros, " +
            $"{result.CommunityResultsDeleted} resultados coletivos e {result.InstallationsDeleted} instalações removidos.");
        return 0;
    }

    private static async Task<int> ExportAuditAsync(
        NovaisBoostDbContext database,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        var records = await database.AuditLog.AsNoTracking()
            .OrderByDescending(row => row.At)
            .ThenByDescending(row => row.Id)
            .Take(10_000)
            .ToListAsync(cancellationToken);
        var audit = records.Select(row =>
        {
            using var details = JsonDocument.Parse(row.Details);
            return new AuditExportRow(row.Id, row.At, row.AdminId, row.Action, row.Target, details.RootElement.Clone());
        }).ToArray();
        await output.WriteLineAsync(JsonSerializer.Serialize(audit, JsonOptions));
        return 0;
    }

    private static async Task<int> SeedDemoAsync(
        NovaisBoostDbContext database,
        TextWriter output,
        CancellationToken cancellationToken)
    {
        if (await database.Installations.AnyAsync(row => row.Id == DemoInstallationId, cancellationToken))
        {
            await output.WriteLineAsync("O conjunto de demonstração já existe.");
            return 0;
        }

        var now = DateTimeOffset.UtcNow;
        var report = DemoReportFactory.Create(DemoInstallationId, now);
        var errors = RunReportValidator.Validate(report);
        if (errors.Count > 0)
        {
            await output.WriteLineAsync("O relatório de demonstração não corresponde ao contrato atual.");
            return 1;
        }

        var redacted = RunReportPrivacyRedactor.Redact(report, "[redigido]", [report.Identification.PcName!]);
        var body = RunReportJson.Serialize(redacted);
        var reportId = Guid.NewGuid();
        var runId = Guid.NewGuid();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        database.Installations.Add(new InstallationRecord
        {
            Id = DemoInstallationId,
            PcName = "Demo PC 01",
            TokenHash = "seed-demo-token-disabled",
            FirstSeen = now,
            LastSeen = now,
            AppVersion = "0.1.0-demo",
            HwClass = "amd/nvidia",
            WindowsBuild = "26100",
            Suspect = false
        });
        database.ReportsRaw.Add(new RawReportRecord
        {
            Id = reportId,
            InstallationId = DemoInstallationId,
            ReceivedAt = now,
            Sha256 = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(body))),
            SchemaVersion = report.SchemaVersion,
            Body = body,
            ProjectedAt = now
        });
        ProjectedRunStorage.Add(database, RunReportProjector.Project(runId, reportId, DemoInstallationId, redacted));
        database.AuditLog.Add(CreateAudit(null, "seed_demo", null, "{\"created\":true}"));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        await output.WriteLineAsync("Dados sintéticos de demonstração criados.");
        return 0;
    }

    private static bool IsValidCommand(string[] args) => args switch
    {
        ["admin", "create", "--email", _] => true,
        ["admin", "reset-totp", "--email", _] => true,
        ["beta-code", "create", "--label", _] => true,
        ["session", "start"] => true,
        ["session", "start", "--label", _] => true,
        ["session", "stop"] => true,
        ["session", "stop", "--backup-ok"] => true,
        ["reprocess"] => true,
        ["reprocess", "--since", _] => true,
        ["retention", "run"] => true,
        ["export", "audit"] => true,
        ["seed-demo"] => true,
        _ => false
    };

    private static bool TryNormalizeEmail(string value, out string normalized)
    {
        normalized = value.Trim().ToLowerInvariant();
        return normalized.Length <= 254 && MailAddress.TryCreate(normalized, out var address) &&
            string.Equals(address.Address, normalized, StringComparison.OrdinalIgnoreCase);
    }

    private static AuditLogRecord CreateAudit(Guid? adminId, string action, string? target, string details) => new()
    {
        Id = Guid.NewGuid(),
        At = DateTimeOffset.UtcNow,
        AdminId = adminId,
        Action = action,
        Target = target,
        Details = details
    };

    private static string GenerateSecret(int byteCount) =>
        Convert.ToBase64String(RandomNumberGenerator.GetBytes(byteCount)).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string EncodeBase32(ReadOnlySpan<byte> value)
    {
        const string alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";
        var result = new StringBuilder((value.Length * 8 + 4) / 5);
        var buffer = 0;
        var bitsInBuffer = 0;
        foreach (var item in value)
        {
            buffer = (buffer << 8) | item;
            bitsInBuffer += 8;
            while (bitsInBuffer >= 5)
            {
                bitsInBuffer -= 5;
                result.Append(alphabet[(buffer >> bitsInBuffer) & 31]);
            }
        }

        if (bitsInBuffer > 0)
        {
            result.Append(alphabet[(buffer << (5 - bitsInBuffer)) & 31]);
        }

        return result.ToString();
    }

    private static string OtpAuthUri(string email, string secret) =>
        $"otpauth://totp/NOVAIS%20boost:{Uri.EscapeDataString(email)}?secret={secret}&issuer=NOVAIS%20boost&algorithm=SHA1&digits=6&period=30";

    private static async Task WriteUsageAsync(TextWriter output)
    {
        await output.WriteLineAsync("novais-server admin create --email <e-mail>");
        await output.WriteLineAsync("novais-server admin reset-totp --email <e-mail>");
        await output.WriteLineAsync("novais-server beta-code create --label <rótulo>");
        await output.WriteLineAsync("novais-server session start [--label <rótulo>]");
        await output.WriteLineAsync("novais-server session stop [--backup-ok]");
        await output.WriteLineAsync("novais-server reprocess [--since <ISO-8601>]");
        await output.WriteLineAsync("novais-server retention run");
        await output.WriteLineAsync("novais-server export audit");
        await output.WriteLineAsync("novais-server seed-demo (somente fora de Production)");
    }

    private sealed record AuditExportRow(Guid Id, DateTimeOffset At, Guid? AdminId, string Action, string? Target, JsonElement Details);
}
