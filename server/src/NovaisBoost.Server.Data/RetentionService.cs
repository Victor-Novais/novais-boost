using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace NovaisBoost.Server.Data;

public sealed record RetentionRunResult(
    int RetentionMonths,
    DateTimeOffset Cutoff,
    int RawReportsDeleted,
    int ErrorReportsDeleted,
    int CommunityResultsDeleted,
    int InstallationsDeleted);

public sealed class RetentionService
{
    public const string RetentionMonthsSettingKey = "retention_months";
    public const int DefaultRetentionMonths = 12;
    private const int MaximumRetentionMonths = 120;

    public static async Task<RetentionRunResult> RunOnceAsync(
        NovaisBoostDbContext database,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        var retentionMonths = await ReadRetentionMonthsAsync(database, cancellationToken);
        var cutoff = now.ToUniversalTime().AddMonths(-retentionMonths);

        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var rawReportsDeleted = await database.ReportsRaw
            .Where(row => row.ReceivedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
        var errorReportsDeleted = await database.ErrorReports
            .Where(row => row.ReceivedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
        var communityResultsDeleted = await database.CommunityResults
            .Where(row => row.ReceivedAt < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
        var installationsDeleted = await database.Installations
            .Where(row => row.LastSeen < cutoff)
            .ExecuteDeleteAsync(cancellationToken);

        database.AuditLog.Add(new AuditLogRecord
        {
            Id = Guid.NewGuid(),
            At = now.ToUniversalTime(),
            Action = "retention.run",
            Target = null,
            Details = JsonSerializer.Serialize(new
            {
                retentionMonths,
                cutoff,
                rawReportsDeleted,
                errorReportsDeleted,
                communityResultsDeleted,
                installationsDeleted
            })
        });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new RetentionRunResult(
            retentionMonths,
            cutoff,
            rawReportsDeleted,
            errorReportsDeleted,
            communityResultsDeleted,
            installationsDeleted);
    }

    private static async Task<int> ReadRetentionMonthsAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var setting = await database.Settings.AsNoTracking()
            .SingleOrDefaultAsync(row => row.Key == RetentionMonthsSettingKey, cancellationToken);
        if (setting is null)
        {
            return DefaultRetentionMonths;
        }

        int months;
        try
        {
            months = JsonSerializer.Deserialize<int>(setting.Value);
        }
        catch (JsonException exception)
        {
            throw new InvalidOperationException("The retention_months setting must be a JSON integer.", exception);
        }

        if (months is < 1 or > MaximumRetentionMonths)
        {
            throw new InvalidOperationException($"The retention_months setting must be between 1 and {MaximumRetentionMonths}.");
        }

        return months;
    }
}
