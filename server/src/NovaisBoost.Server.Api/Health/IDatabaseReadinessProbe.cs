namespace NovaisBoost.Server.Api.Health;

public interface IDatabaseReadinessProbe
{
    ValueTask<bool> IsReadyAsync(CancellationToken cancellationToken);
}

internal sealed class UnconfiguredDatabaseReadinessProbe : IDatabaseReadinessProbe
{
    public ValueTask<bool> IsReadyAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(false);
    }
}
