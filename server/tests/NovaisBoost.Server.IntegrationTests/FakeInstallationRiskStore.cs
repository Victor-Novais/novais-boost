using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.IntegrationTests;

internal sealed class FakeInstallationRiskStore : IInstallationRiskStore
{
    public List<Guid> InvalidSchemaInstallations { get; } = [];
    public List<Guid> RateLimitedInstallations { get; } = [];

    public ValueTask RecordInvalidSchemaAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        InvalidSchemaInstallations.Add(installationId);
        return ValueTask.CompletedTask;
    }

    public ValueTask MarkRateLimitedAsync(Guid installationId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        RateLimitedInstallations.Add(installationId);
        return ValueTask.CompletedTask;
    }
}
