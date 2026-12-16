using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.Api.Reports;

public interface IReportIngestionStore
{
    ValueTask<StoredReportResult> StoreAsync(
        Guid installationId,
        int schemaVersion,
        string sha256,
        string redactedJson,
        CancellationToken cancellationToken);
}

public enum StoredReportStatus
{
    Accepted,
    Duplicate,
    Unavailable
}

public sealed record StoredReportResult(StoredReportStatus Status, Guid RunId);

internal sealed class UnavailableReportIngestionStore : IReportIngestionStore
{
    public ValueTask<StoredReportResult> StoreAsync(
        Guid installationId,
        int schemaVersion,
        string sha256,
        string redactedJson,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sha256);
        ArgumentNullException.ThrowIfNull(redactedJson);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new StoredReportResult(StoredReportStatus.Unavailable, Guid.Empty));
    }
}
