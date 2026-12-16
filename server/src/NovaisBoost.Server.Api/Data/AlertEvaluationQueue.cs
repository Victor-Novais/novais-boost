using System.Threading.Channels;

namespace NovaisBoost.Server.Api.Data;

public interface IAlertEvaluationSignal
{
    void RequestEvaluation();
    ValueTask<bool> WaitForRequestAsync(CancellationToken cancellationToken);
    bool TryReadRequest();
}

public sealed class AlertEvaluationSignal : IAlertEvaluationSignal
{
    private readonly Channel<byte> _requests = Channel.CreateBounded<byte>(new BoundedChannelOptions(1)
    {
        SingleReader = true,
        SingleWriter = false,
        FullMode = BoundedChannelFullMode.DropWrite
    });

    public void RequestEvaluation() => _requests.Writer.TryWrite(0);

    public ValueTask<bool> WaitForRequestAsync(CancellationToken cancellationToken) => _requests.Reader.WaitToReadAsync(cancellationToken);

    public bool TryReadRequest() => _requests.Reader.TryRead(out _);
}
