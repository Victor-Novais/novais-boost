using System.Data;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Community;
using NovaisBoost.Server.Api.Health;
using NovaisBoost.Server.Api.Installations;
using NovaisBoost.Server.Api.Reports;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Data;

internal sealed class PostgresDatabaseReadinessProbe(NovaisBoostDbContext database) : IDatabaseReadinessProbe
{
    public async ValueTask<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await database.Database.CanConnectAsync(cancellationToken);
        }
        catch (Exception exception) when (IsDatabaseUnavailable(exception))
        {
            return false;
        }
    }

    internal static bool IsDatabaseUnavailable(Exception exception) =>
        exception is NpgsqlException or TimeoutException or InvalidOperationException;
}

internal sealed class PostgresInstallationTokenStore(NovaisBoostDbContext database, TimeProvider clock) : IInstallationTokenStore
{
    public async ValueTask<InstallationTokenLookup> FindByTokenHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        try
        {
            var installation = await database.Installations.SingleOrDefaultAsync(row => row.TokenHash == tokenHash, cancellationToken);
            if (installation is null)
            {
                return new InstallationTokenLookup(InstallationTokenLookupStatus.NotFound);
            }

            if (installation.RevokedAt is not null)
            {
                return new InstallationTokenLookup(InstallationTokenLookupStatus.Revoked);
            }

            installation.LastSeen = clock.GetUtcNow();
            await database.SaveChangesAsync(cancellationToken);
            return new InstallationTokenLookup(
                InstallationTokenLookupStatus.Active,
                new InstallationTokenIdentity(installation.Id, installation.PcName));
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception))
        {
            return new InstallationTokenLookup(InstallationTokenLookupStatus.Unavailable);
        }
    }
}

internal sealed class PostgresInstallationRegistrationStore(NovaisBoostDbContext database) : IInstallationRegistrationStore
{
    public async ValueTask<InstallationRegistrationResult> RegisterAsync(
        string betaCodeHash,
        InstallationRegistration registration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(betaCodeHash);
        ArgumentNullException.ThrowIfNull(registration);

        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
            var betaCode = await database.BetaCodes.SingleOrDefaultAsync(row => row.CodeHash == betaCodeHash, cancellationToken);
            if (betaCode is null)
            {
                return new InstallationRegistrationResult(InstallationRegistrationStatus.InvalidBetaCode);
            }

            if (betaCode.RevokedAt is not null)
            {
                return new InstallationRegistrationResult(InstallationRegistrationStatus.RevokedBetaCode);
            }

            var installation = await database.Installations.SingleOrDefaultAsync(row => row.Id == registration.InstallationId, cancellationToken);
            if (installation?.RevokedAt is not null)
            {
                return new InstallationRegistrationResult(InstallationRegistrationStatus.RevokedInstallation);
            }

            var status = installation is null
                ? InstallationRegistrationStatus.Created
                : InstallationRegistrationStatus.Rotated;
            if (installation is null)
            {
                installation = new InstallationRecord
                {
                    Id = registration.InstallationId,
                    PcName = registration.PcName,
                    TokenHash = registration.TokenHash,
                    FirstSeen = registration.SeenAt.ToUniversalTime(),
                    LastSeen = registration.SeenAt.ToUniversalTime(),
                    AppVersion = registration.AppVersion,
                    HwClass = "other/other",
                    Suspect = false
                };
                database.Installations.Add(installation);
            }
            else
            {
                installation.PcName = registration.PcName;
                installation.TokenHash = registration.TokenHash;
                installation.LastSeen = registration.SeenAt.ToUniversalTime();
                installation.AppVersion = registration.AppVersion;
            }

            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new InstallationRegistrationResult(status);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
            return new InstallationRegistrationResult(InstallationRegistrationStatus.Unavailable);
        }
    }
}

internal sealed class PostgresInstallationDeletionStore(NovaisBoostDbContext database) : IInstallationDeletionStore
{
    public async ValueTask<InstallationDeletionStatus> DeleteAllAsync(Guid installationId, CancellationToken cancellationToken)
    {
        if (installationId == Guid.Empty)
        {
            throw new ArgumentException("Installation ID must not be empty.", nameof(installationId));
        }

        try
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var installation = await database.Installations.SingleOrDefaultAsync(row => row.Id == installationId, cancellationToken);
            if (installation is null)
            {
                await transaction.CommitAsync(cancellationToken);
                return InstallationDeletionStatus.AlreadyDeleted;
            }

            database.AuditLog.Add(new AuditLogRecord
            {
                Id = Guid.NewGuid(),
                At = DateTimeOffset.UtcNow,
                Action = "installation.self_delete",
                Target = null,
                Details = "{\"source\":\"self_service\"}"
            });
            database.Installations.Remove(installation);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return InstallationDeletionStatus.Deleted;
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
            return InstallationDeletionStatus.Unavailable;
        }
    }
}

internal sealed class PostgresReportIngestionStore(
    NovaisBoostDbContext database,
    TimeProvider clock,
    IAlertEvaluationSignal alertEvaluationSignal) : IReportIngestionStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public async ValueTask<StoredReportResult> StoreAsync(
        Guid installationId,
        int schemaVersion,
        string sha256,
        string redactedJson,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256);
        ArgumentException.ThrowIfNullOrWhiteSpace(redactedJson);
        var existing = await TryFindDuplicateAsync(sha256, cancellationToken);
        if (existing is not null)
        {
            return new StoredReportResult(StoredReportStatus.Duplicate, existing.Value);
        }

        RunReport? report;
        try
        {
            report = JsonSerializer.Deserialize<RunReport>(redactedJson, SerializerOptions);
        }
        catch (JsonException)
        {
            return new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty);
        }

        if (report is null || report.SchemaVersion != schemaVersion)
        {
            return new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty);
        }

        var reportId = Guid.NewGuid();
        var runId = Guid.NewGuid();
        var projection = RunReportProjector.Project(runId, reportId, installationId, report);
        var receivedAt = clock.GetUtcNow();
        var rawReport = new RawReportRecord
        {
            Id = reportId,
            InstallationId = installationId,
            ReceivedAt = receivedAt,
            Sha256 = sha256,
            SchemaVersion = schemaVersion,
            Body = redactedJson,
            ProjectedAt = receivedAt
        };

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var installation = await database.Installations.SingleOrDefaultAsync(row => row.Id == installationId, cancellationToken);
            if (installation is null || installation.RevokedAt is not null)
            {
                return new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty);
            }

            var gpus = report.HardwareAndSystem.Gpus;
            installation.HwClass = RunReportProjector.HardwareClass(report.HardwareAndSystem.Cpu, gpus.Count == 0 ? null : gpus[0].Model);
            installation.WindowsBuild = report.HardwareAndSystem.WindowsBuild;
            installation.AppVersion = report.Identification.AppVersion;
            database.ReportsRaw.Add(rawReport);
            ProjectedRunStorage.Add(database, projection);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            alertEvaluationSignal.RequestEvaluation();
            return new StoredReportResult(StoredReportStatus.Accepted, runId);
        }
        catch (DbUpdateException exception) when (exception.GetBaseException() is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            await transaction.RollbackAsync(cancellationToken);
            database.ChangeTracker.Clear();
            var duplicateRunId = await TryFindDuplicateAsync(sha256, cancellationToken);
            if (duplicateRunId is not null)
            {
                return new StoredReportResult(StoredReportStatus.Duplicate, duplicateRunId.Value);
            }

            return new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
            return new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty);
        }
    }

    private async ValueTask<Guid?> TryFindDuplicateAsync(string sha256, CancellationToken cancellationToken)
    {
        try
        {
            var rawId = await database.ReportsRaw.AsNoTracking()
                .Where(row => row.Sha256 == sha256)
                .Select(row => (Guid?)row.Id)
                .SingleOrDefaultAsync(cancellationToken);
            return rawId is null
                ? null
                : await database.Runs.AsNoTracking()
                    .Where(run => run.ReportId == rawId.Value)
                    .Select(run => (Guid?)run.Id)
                    .SingleOrDefaultAsync(cancellationToken);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception))
        {
            return null;
        }
    }

}

internal sealed class PostgresErrorReportStore(NovaisBoostDbContext database, IAlertEvaluationSignal alertEvaluationSignal) : IErrorReportStore
{
    public async ValueTask<ErrorReportStoreStatus> StoreAsync(
        Guid installationId,
        ErrorReport report,
        string redactedJson,
        DateTimeOffset receivedAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrWhiteSpace(redactedJson);
        try
        {
            database.ErrorReports.Add(new ErrorReportRecord
            {
                Id = Guid.NewGuid(),
                InstallationId = installationId,
                ReceivedAt = receivedAt.ToUniversalTime(),
                AppVersion = report.Version,
                WindowsBuild = report.WindowsBuild,
                Type = report.Type,
                Message = report.Message,
                StackSignature = Signature(report.Type, report.Stack),
                Body = redactedJson
            });
            await database.SaveChangesAsync(cancellationToken);
            alertEvaluationSignal.RequestEvaluation();
            return ErrorReportStoreStatus.Stored;
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
            return ErrorReportStoreStatus.Unavailable;
        }
    }

    private static string Signature(string type, IEnumerable<string> stack) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{type}\n{string.Join('\n', stack)}")));
}

internal sealed class PostgresCommunityResultsStore(NovaisBoostDbContext database) : ICommunityResultsStore
{
    public async ValueTask<CommunityWriteStatus> StoreAsync(
        Guid installationId,
        IReadOnlyList<CommunityResultRow> rows,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        try
        {
            var receivedAt = DateTimeOffset.UtcNow;
            database.CommunityResults.AddRange(rows.Select(row => new CommunityResultRecord
            {
                Id = Guid.NewGuid(),
                InstallationId = installationId,
                ReceivedAt = receivedAt,
                Cpu = row.Cpu,
                Gpu = row.Gpu,
                RamGb = row.RamGb,
                RamMts = row.RamMts,
                WindowsBuild = row.WindowsBuild,
                Month = row.Month,
                Tweak = row.Tweak,
                Group = row.Group,
                Game = row.Game,
                Verdict = row.Verdict,
                AverageFpsChange = row.AverageFpsChange,
                OnePercentLowChange = row.OnePercentLowChange,
                CiLowPercent = row.CiLowPercent,
                CiHighPercent = row.CiHighPercent,
                AppVersion = row.AppVersion,
                HwClass = RunReportProjector.HardwareClass(row.Cpu, row.Gpu)
            }));
            await database.SaveChangesAsync(cancellationToken);
            return CommunityWriteStatus.Stored;
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
            return CommunityWriteStatus.Unavailable;
        }
    }

    public async ValueTask<CommunityReadResult> GetEvidenceSamplesAsync(
        string cpu,
        string gpu,
        int maximumRows,
        CancellationToken cancellationToken)
    {
        try
        {
            var samples = await database.CommunityResults.AsNoTracking()
                .Where(row => row.Cpu == cpu && row.Gpu == gpu)
                .OrderByDescending(row => row.ReceivedAt)
                .Take(maximumRows)
                .Select(row => new CommunityAggregateSample(row.Cpu, row.Gpu, row.Tweak, row.OnePercentLowChange, row.Verdict))
                .ToListAsync(cancellationToken);
            return new CommunityReadResult(CommunityReadStatus.Available, samples);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception))
        {
            return new CommunityReadResult(CommunityReadStatus.Unavailable, []);
        }
    }

    public async ValueTask<CommunityReadResult> GetSummarySamplesAsync(int maximumRows, CancellationToken cancellationToken)
    {
        try
        {
            var samples = await database.CommunityResults.AsNoTracking()
                .OrderByDescending(row => row.ReceivedAt)
                .Take(maximumRows)
                .Select(row => new CommunityAggregateSample(row.Cpu, row.Gpu, row.Tweak, row.OnePercentLowChange, row.Verdict))
                .ToListAsync(cancellationToken);
            return new CommunityReadResult(CommunityReadStatus.Available, samples);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception))
        {
            return new CommunityReadResult(CommunityReadStatus.Unavailable, []);
        }
    }
}
