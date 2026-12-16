using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Core;

namespace NovaisBoost.Server.Data;

public sealed record ReportReprocessResult(int Processed, int AlreadyProjected, int Failed);

public static class ReportReprocessor
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };

    public static async Task<ReportReprocessResult> RunAsync(
        NovaisBoostDbContext database,
        DateTimeOffset? since,
        DateTimeOffset now,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        var sinceUtc = since?.ToUniversalTime();
        var reportIds = await database.ReportsRaw.AsNoTracking()
            .Where(row => (row.ProjectedAt == null || row.ProjectionError != null) &&
                (sinceUtc == null || row.ReceivedAt >= sinceUtc))
            .OrderBy(row => row.ReceivedAt)
            .Select(row => row.Id)
            .ToArrayAsync(cancellationToken);
        var processed = 0;
        var alreadyProjected = 0;
        var failed = 0;

        foreach (var reportId in reportIds)
        {
            await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
            var raw = await database.ReportsRaw.SingleAsync(row => row.Id == reportId, cancellationToken);
            if (await database.Runs.AnyAsync(row => row.ReportId == reportId, cancellationToken))
            {
                raw.ProjectedAt = now.ToUniversalTime();
                raw.ProjectionError = null;
                alreadyProjected++;
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                database.ChangeTracker.Clear();
                continue;
            }

            RunReport? report;
            try
            {
                report = JsonSerializer.Deserialize<RunReport>(raw.Body, SerializerOptions);
            }
            catch (JsonException)
            {
                report = null;
            }

            var validationErrors = report is null ? [] : RunReportValidator.Validate(report);
            if (report is null || report.SchemaVersion != raw.SchemaVersion || validationErrors.Count > 0)
            {
                raw.ProjectionError = "invalid_report";
                failed++;
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                database.ChangeTracker.Clear();
                continue;
            }

            ProjectedRun projection;
            try
            {
                var runId = Guid.NewGuid();
                projection = RunReportProjector.Project(runId, raw.Id, raw.InstallationId, report);
            }
            catch (ArgumentException)
            {
                raw.ProjectedAt = null;
                raw.ProjectionError = "invalid_report";
                await database.SaveChangesAsync(cancellationToken);
                await transaction.CommitAsync(cancellationToken);
                failed++;
                database.ChangeTracker.Clear();
                continue;
            }

            ProjectedRunStorage.Add(database, projection);
            raw.ProjectedAt = now.ToUniversalTime();
            raw.ProjectionError = null;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            processed++;
            database.ChangeTracker.Clear();
        }

        database.AuditLog.Add(new AuditLogRecord
        {
            Id = Guid.NewGuid(),
            At = now.ToUniversalTime(),
            Action = "reports.reprocess",
            Target = null,
            Details = JsonSerializer.Serialize(new { processed, alreadyProjected, failed, since = sinceUtc })
        });
        await database.SaveChangesAsync(cancellationToken);
        return new ReportReprocessResult(processed, alreadyProjected, failed);
    }

}
