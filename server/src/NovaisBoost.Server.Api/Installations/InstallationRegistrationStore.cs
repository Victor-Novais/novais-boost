namespace NovaisBoost.Server.Api.Installations;

public interface IInstallationRegistrationStore
{
    ValueTask<InstallationRegistrationResult> RegisterAsync(
        string betaCodeHash,
        InstallationRegistration registration,
        CancellationToken cancellationToken);
}

public sealed record InstallationRegistration(
    Guid InstallationId,
    string PcName,
    string AppVersion,
    string TokenHash,
    DateTimeOffset SeenAt);

public enum InstallationRegistrationStatus
{
    Created,
    Rotated,
    InvalidBetaCode,
    RevokedBetaCode,
    RevokedInstallation,
    Unavailable
}

public sealed record InstallationRegistrationResult(InstallationRegistrationStatus Status);

internal sealed class UnavailableInstallationRegistrationStore : IInstallationRegistrationStore
{
    public ValueTask<InstallationRegistrationResult> RegisterAsync(
        string betaCodeHash,
        InstallationRegistration registration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(betaCodeHash);
        ArgumentNullException.ThrowIfNull(registration);
        cancellationToken.ThrowIfCancellationRequested();

        return ValueTask.FromResult(new InstallationRegistrationResult(InstallationRegistrationStatus.Unavailable));
    }
}
