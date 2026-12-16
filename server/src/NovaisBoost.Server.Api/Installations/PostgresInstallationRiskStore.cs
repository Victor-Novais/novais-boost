using Microsoft.EntityFrameworkCore;
using NovaisBoost.Server.Api.Data;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Installations;

internal sealed class PostgresInstallationRiskStore(NovaisBoostDbContext database) : IInstallationRiskStore
{
    private static readonly TimeSpan InvalidSchemaWindow = TimeSpan.FromHours(24);
    private const int InvalidSchemaThreshold = 3;

    public async ValueTask RecordInvalidSchemaAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            var cutoff = now - InvalidSchemaWindow;
            await database.Installations
                .Where(row => row.Id == installationId && row.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.InvalidSchemaCount, row => row.InvalidSchemaWindowStartedAt == null || row.InvalidSchemaWindowStartedAt <= cutoff
                        ? 1
                        : row.InvalidSchemaCount < InvalidSchemaThreshold ? row.InvalidSchemaCount + 1 : InvalidSchemaThreshold)
                    .SetProperty(row => row.InvalidSchemaWindowStartedAt, row => row.InvalidSchemaWindowStartedAt == null || row.InvalidSchemaWindowStartedAt <= cutoff
                        ? now
                        : row.InvalidSchemaWindowStartedAt)
                    .SetProperty(row => row.Suspect, row => row.Suspect ||
                        (row.InvalidSchemaWindowStartedAt == null || row.InvalidSchemaWindowStartedAt <= cutoff
                            ? 1
                            : row.InvalidSchemaCount < InvalidSchemaThreshold ? row.InvalidSchemaCount + 1 : InvalidSchemaThreshold) >= InvalidSchemaThreshold)
                    .SetProperty(row => row.SuspectMarkedAt, row =>
                        (row.InvalidSchemaWindowStartedAt == null || row.InvalidSchemaWindowStartedAt <= cutoff
                            ? 1
                            : row.InvalidSchemaCount < InvalidSchemaThreshold ? row.InvalidSchemaCount + 1 : InvalidSchemaThreshold) >= InvalidSchemaThreshold
                            ? now
                            : row.SuspectMarkedAt), cancellationToken);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
        }
    }

    public async ValueTask MarkRateLimitedAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        try
        {
            await database.Installations
                .Where(row => row.Id == installationId && row.RevokedAt == null)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(row => row.Suspect, true)
                    .SetProperty(row => row.SuspectMarkedAt, now), cancellationToken);
        }
        catch (Exception exception) when (PostgresDatabaseReadinessProbe.IsDatabaseUnavailable(exception) || exception is DbUpdateException)
        {
        }
    }

}
