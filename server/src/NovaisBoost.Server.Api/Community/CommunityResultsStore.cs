namespace NovaisBoost.Server.Api.Community;

public interface ICommunityResultsStore
{
    ValueTask<CommunityWriteStatus> StoreAsync(
        Guid installationId,
        IReadOnlyList<CommunityResultRow> rows,
        CancellationToken cancellationToken);

    ValueTask<CommunityReadResult> GetEvidenceSamplesAsync(
        string cpu,
        string gpu,
        int maximumRows,
        CancellationToken cancellationToken);

    ValueTask<CommunityReadResult> GetSummarySamplesAsync(
        int maximumRows,
        CancellationToken cancellationToken);
}

public sealed record CommunityResultRow(
    string Cpu,
    string Gpu,
    int RamGb,
    int RamMts,
    string WindowsBuild,
    string Month,
    string Tweak,
    string Group,
    string Game,
    string Verdict,
    double AverageFpsChange,
    double OnePercentLowChange,
    double CiLowPercent,
    double CiHighPercent,
    string AppVersion);

public sealed record CommunityAggregateSample(string Cpu, string Gpu, string Tweak, double Change, string Verdict);

public enum CommunityWriteStatus
{
    Stored,
    Unavailable
}

public enum CommunityReadStatus
{
    Available,
    Unavailable
}

public sealed record CommunityReadResult(CommunityReadStatus Status, IReadOnlyList<CommunityAggregateSample> Samples);

internal sealed class UnavailableCommunityResultsStore : ICommunityResultsStore
{
    public ValueTask<CommunityWriteStatus> StoreAsync(
        Guid installationId,
        IReadOnlyList<CommunityResultRow> rows,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rows);
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(CommunityWriteStatus.Unavailable);
    }

    public ValueTask<CommunityReadResult> GetEvidenceSamplesAsync(
        string cpu,
        string gpu,
        int maximumRows,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new CommunityReadResult(CommunityReadStatus.Unavailable, []));
    }

    public ValueTask<CommunityReadResult> GetSummarySamplesAsync(
        int maximumRows,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(new CommunityReadResult(CommunityReadStatus.Unavailable, []));
    }
}
