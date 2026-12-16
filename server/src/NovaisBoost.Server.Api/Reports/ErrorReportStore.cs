using NovaisBoost.Core;

namespace NovaisBoost.Server.Api.Reports;

public interface IErrorReportStore
{
    ValueTask<ErrorReportStoreStatus> StoreAsync(
        Guid installationId,
        ErrorReport report,
        string redactedJson,
        DateTimeOffset receivedAt,
        CancellationToken cancellationToken);
}

public enum ErrorReportStoreStatus
{
    Stored,
    Unavailable
}

internal sealed class UnavailableErrorReportStore : IErrorReportStore
{
    public ValueTask<ErrorReportStoreStatus> StoreAsync(
        Guid installationId,
        ErrorReport report,
        string redactedJson,
        DateTimeOffset receivedAt,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentException.ThrowIfNullOrWhiteSpace(redactedJson);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(ErrorReportStoreStatus.Unavailable);
    }
}
