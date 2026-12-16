using Microsoft.EntityFrameworkCore;

namespace NovaisBoost.Server.Data;

public static class MaterializedStatsViews
{
    private static readonly string[] RefreshStatements =
    [
        "REFRESH MATERIALIZED VIEW CONCURRENTLY mv_tweak_stats",
        "REFRESH MATERIALIZED VIEW CONCURRENTLY mv_rule_stats",
        "REFRESH MATERIALIZED VIEW CONCURRENTLY mv_version_stats",
        "REFRESH MATERIALIZED VIEW CONCURRENTLY mv_hw_stats"
    ];

    public static async Task RefreshAsync(NovaisBoostDbContext database, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        foreach (var statement in RefreshStatements)
        {
            await database.Database.ExecuteSqlRawAsync(statement, cancellationToken);
        }
    }
}
