using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Data;

public sealed partial class RetentionJob(
    IServiceScopeFactory scopeFactory,
    TimeProvider clock,
    IConfiguration configuration,
    ILogger<RetentionJob> logger) : BackgroundService
{
    private static readonly TimeSpan RunInterval = TimeSpan.FromHours(24);

    public async Task<RetentionRunResult> RunOnceAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<NovaisBoostDbContext>();
        return await RetentionService.RunOnceAsync(database, clock.GetUtcNow(), cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            return;
        }

        using var timer = new PeriodicTimer(RunInterval);
        do
        {
            try
            {
                var result = await RunOnceAsync(stoppingToken);
                LogRetentionCompleted(logger, result.RawReportsDeleted, result.ErrorReportsDeleted,
                    result.CommunityResultsDeleted, result.InstallationsDeleted, result.RetentionMonths);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                LogRetentionFailed(logger, exception);
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    [LoggerMessage(EventId = 6002, Level = LogLevel.Information,
        Message = "Retention run completed: {RawReportsDeleted} raw reports, {ErrorReportsDeleted} error reports, {CommunityResultsDeleted} community results, and {InstallationsDeleted} installations removed using a {RetentionMonths}-month window.")]
    private static partial void LogRetentionCompleted(
        ILogger logger,
        int rawReportsDeleted,
        int errorReportsDeleted,
        int communityResultsDeleted,
        int installationsDeleted,
        int retentionMonths);

    [LoggerMessage(EventId = 6003, Level = LogLevel.Error, Message = "Retention run failed.")]
    private static partial void LogRetentionFailed(ILogger logger, Exception exception);
}
