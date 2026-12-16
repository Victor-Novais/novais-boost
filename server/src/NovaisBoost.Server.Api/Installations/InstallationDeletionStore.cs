namespace NovaisBoost.Server.Api.Installations;

public interface IInstallationDeletionStore
{
    ValueTask<InstallationDeletionStatus> DeleteAllAsync(
        Guid installationId,
        CancellationToken cancellationToken);
}

public enum InstallationDeletionStatus
{
    Deleted,
    AlreadyDeleted,
    Unavailable
}

internal sealed class UnavailableInstallationDeletionStore : IInstallationDeletionStore
{
    public ValueTask<InstallationDeletionStatus> DeleteAllAsync(
        Guid installationId,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(InstallationDeletionStatus.Unavailable);
    }
}
