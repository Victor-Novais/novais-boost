using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace NovaisBoost.Server.Api.Data;

public sealed partial class AlertEvaluationJob(
    IServiceScopeFactory scopeFactory,
    IAlertEvaluationSignal queue,
    IConfiguration configuration,
    ILogger<AlertEvaluationJob> logger) : BackgroundService
{
    private static readonly TimeSpan EvaluationInterval = TimeSpan.FromMinutes(5);

    public async Task EvaluateOnceAsync(CancellationToken cancellationToken = default)
    {
        await using var scope = scopeFactory.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<AlertEvaluator>().EvaluateOnceAsync(cancellationToken);
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!configuration.GetValue<bool>("Database:MigrateOnStartup"))
        {
            return;
        }

        try
        {
            await RunSafelyAsync(stoppingToken);
            using var timer = new PeriodicTimer(EvaluationInterval);
            var timerWait = timer.WaitForNextTickAsync(stoppingToken).AsTask();
            var requestWait = queue.WaitForRequestAsync(stoppingToken).AsTask();
            while (!stoppingToken.IsCancellationRequested)
            {
                var completed = await Task.WhenAny(timerWait, requestWait);
                if (completed == requestWait)
                {
                    if (!await requestWait)
                    {
                        return;
                    }

                    while (queue.TryReadRequest()) { }
                    requestWait = queue.WaitForRequestAsync(stoppingToken).AsTask();
                }
                else
                {
                    if (!await timerWait)
                    {
                        return;
                    }

                    timerWait = timer.WaitForNextTickAsync(stoppingToken).AsTask();
                }

                await RunSafelyAsync(stoppingToken);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
        }
    }

    private async Task RunSafelyAsync(CancellationToken cancellationToken)
    {
        try
        {
            await EvaluateOnceAsync(cancellationToken);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            LogEvaluationFailed(logger, exception.GetType().Name);
        }
    }

    [LoggerMessage(EventId = 6010, Level = LogLevel.Error, Message = "Alert evaluation failed ({ExceptionType}).")]
    private static partial void LogEvaluationFailed(ILogger logger, string exceptionType);
}
