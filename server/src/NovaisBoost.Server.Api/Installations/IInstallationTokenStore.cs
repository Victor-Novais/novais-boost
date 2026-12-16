namespace NovaisBoost.Server.Api.Installations;

public interface IInstallationTokenStore
{
    ValueTask<InstallationTokenLookup> FindByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken);
}

public enum InstallationTokenLookupStatus
{
    Active,
    Revoked,
    NotFound,
    Unavailable
}

public sealed record InstallationTokenLookup(
    InstallationTokenLookupStatus Status,
    InstallationTokenIdentity? Installation = null);

public sealed record InstallationTokenIdentity(Guid InstallationId, string PcName);

internal sealed class UnavailableInstallationTokenStore : IInstallationTokenStore
{
    public ValueTask<InstallationTokenLookup> FindByTokenHashAsync(
        string tokenHash,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(tokenHash);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new InstallationTokenLookup(InstallationTokenLookupStatus.Unavailable));
    }
}
