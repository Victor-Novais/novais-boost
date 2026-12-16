using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Data;

public sealed partial class StatsRefresher(
    IServiceScopeFactory scopeFactory,
    IConfiguration configuration,
    ILogger<StatsRefresher> logger) : BackgroundService
{
    private static readonly TimeSpan RefreshInterval = TimeSpan.FromMinutes(5);

    public async Task RefreshOnceAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        await MaterializedStatsViews.RefreshAsync(database, cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            return;
        }

        using var timer = new PeriodicTimer(RefreshInterval);
        do
        {
            try
            {
                await RefreshOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogRefreshFailure(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(EventId = 6001, Level = LogLevel.Error, Message = "Failed to refresh community statistics materialized views.")]
    private static partial void LogRefreshFailure(ILogger logger, Exception exception);
}
