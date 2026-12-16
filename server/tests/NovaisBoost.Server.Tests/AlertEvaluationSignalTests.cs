using NovaisBoost.Server.Api.Data;

namespace NovaisBoost.Server.Tests;

public sealed class AlertEvaluationSignalTests
{
    [Fact]
    public async Task RequestsCoalesceUntilTheWorkerConsumesThem()
    {
        var signal = new AlertEvaluationSignal();
        signal.RequestEvaluation();
        signal.RequestEvaluation();

        Assert.True(await signal.WaitForRequestAsync(CancellationToken.None));
        Assert.True(signal.TryReadRequest());
        Assert.False(signal.TryReadRequest());
    }
}
