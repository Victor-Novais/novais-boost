namespace NovaisBoost.Server.Api.Installations;

public interface IInstallationRiskStore
{
    ValueTask RecordInvalidSchemaAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken);
    ValueTask MarkRateLimitedAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken);
}
