namespace NovaisBoost.Server.Api.Reports;

public interface IReportIngestionStore
{
    ValueTask<ReportInstallationLookup> FindInstallationByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken);

    ValueTask<StoredReportResult> StoreAsync(
        Guid installationId,
        int schemaVersion,
        string sha256,
        string redactedJson,
        CancellationToken cancellationToken);
}

public sealed record ReportInstallation(
    Guid InstallationId,
    string PcName);

public enum ReportInstallationLookupStatus
{
    Active,
    Revoked,
    NotFound,
    Unavailable
}

public sealed record ReportInstallationLookup(
    ReportInstallationLookupStatus Status,
    ReportInstallation? Installation = null);

public enum StoredReportStatus
{
    Accepted,
    Duplicate,
    Unavailable
}

public sealed record StoredReportResult(StoredReportStatus Status, Guid RunId);

internal sealed class UnavailableReportIngestionStore : IReportIngestionStore
{
    public ValueTask<ReportInstallationLookup> FindInstallationByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new ReportInstallationLookup(ReportInstallationLookupStatus.Unavailable));
    }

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
