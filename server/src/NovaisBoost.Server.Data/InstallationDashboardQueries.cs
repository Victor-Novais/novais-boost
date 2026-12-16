using Microsoft.EntityFrameworkCore;

namespace NovaisBoost.Server.Data;

public sealed record InstallationDashboardRow(
    Guid Id,
    string PcName,
    DateTimeOffset FirstSeen,
    DateTimeOffset LastSeen,
    string AppVersion,
    string HardwareClass,
    string? WindowsBuild,
    bool Revoked,
    int RunCount,
    DateTimeOffset? LastRunAt,
    int? Health,
    string? Cpu,
    string? Gpu,
    string? WindowsVersion);

public sealed record InstallationDashboardPage(
    IReadOnlyList<InstallationDashboardRow> Items,
    int TotalCount,
    int Page,
    int PageSize);

public static class InstallationDashboardQueries
{
    public const int MaximumPageSize = 100;

    public static async Task<InstallationDashboardPage> GetPageAsync(
        NovaisBoostDbContext database,
        RunQueryFilter filter,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(filter);
        if (page < 0 || pageSize is < 1 or > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(page), $"Installation page must be non-negative and page size between 1 and {MaximumPageSize}.");
        }

        var runs = ApplyRunFilters(database.Runs.AsNoTracking(), filter);
        var installations = database.Installations.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(filter.Search))
        {
            var search = $"%{filter.Search.Trim()}%";
            installations = installations.Where(row =>
                EF.Functions.ILike(row.PcName, search) ||
                runs.Any(run => run.InstallationId == row.Id &&
                    ((run.Cpu != null && EF.Functions.ILike(run.Cpu, search)) ||
                     (run.Gpu != null && EF.Functions.ILike(run.Gpu, search)) ||
                     (run.WindowsVersion != null && EF.Functions.ILike(run.WindowsVersion, search)) ||
                     (run.WindowsBuild != null && EF.Functions.ILike(run.WindowsBuild, search)))));
        }

        var matchingInstallations = installations.Where(installation =>
            runs.Any(run => run.InstallationId == installation.Id));
        var totalCount = await matchingInstallations.CountAsync(cancellationToken);
        var items = await matchingInstallations
            .OrderByDescending(row => row.LastSeen)
            .ThenBy(row => row.Id)
            .Skip(checked(page * pageSize))
            .Take(pageSize)
            .Select(installation => new InstallationDashboardRow(
                installation.Id,
                installation.PcName,
                installation.FirstSeen,
                installation.LastSeen,
                installation.AppVersion,
                installation.HwClass,
                installation.WindowsBuild,
                installation.RevokedAt != null,
                runs.Count(run => run.InstallationId == installation.Id),
                runs.Where(run => run.InstallationId == installation.Id)
                    .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
                    .Select(run => (DateTimeOffset?)run.StartedAt).FirstOrDefault(),
                runs.Where(run => run.InstallationId == installation.Id)
                    .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
                    .Select(run => run.HealthAfter).FirstOrDefault(),
                runs.Where(run => run.InstallationId == installation.Id)
                    .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
                    .Select(run => run.Cpu).FirstOrDefault(),
                runs.Where(run => run.InstallationId == installation.Id)
                    .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
                    .Select(run => run.Gpu).FirstOrDefault(),
                runs.Where(run => run.InstallationId == installation.Id)
                    .OrderByDescending(run => run.StartedAt).ThenByDescending(run => run.Id)
                    .Select(run => run.WindowsVersion).FirstOrDefault()))
            .ToArrayAsync(cancellationToken);

        return new InstallationDashboardPage(items, totalCount, page, pageSize);
    }

    public static async Task<InstallationDashboardRow?> GetByIdAsync(
        NovaisBoostDbContext database,
        Guid id,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        var installation = await database.Installations.AsNoTracking()
            .Where(installation => installation.Id == id)
            .SingleOrDefaultAsync(cancellationToken);
        if (installation is null) return null;

        var latest = await database.Runs.AsNoTracking()
            .Where(run => run.InstallationId == id)
            .OrderByDescending(run => run.StartedAt)
            .ThenByDescending(run => run.Id)
            .Select(run => new { run.StartedAt, run.HealthAfter, run.Cpu, run.Gpu, run.WindowsVersion })
            .FirstOrDefaultAsync(cancellationToken);
        var runCount = await database.Runs.CountAsync(run => run.InstallationId == id, cancellationToken);

        return new InstallationDashboardRow(
            installation.Id,
            installation.PcName,
            installation.FirstSeen,
            installation.LastSeen,
            installation.AppVersion,
            installation.HwClass,
            installation.WindowsBuild,
            installation.RevokedAt is not null,
            runCount,
            latest?.StartedAt,
            latest?.HealthAfter,
            latest?.Cpu,
            latest?.Gpu,
            latest?.WindowsVersion);
    }

    private static IQueryable<RunRecord> ApplyRunFilters(IQueryable<RunRecord> runs, RunQueryFilter filter)
    {
        if (filter.From is { } from) runs = runs.Where(run => run.StartedAt >= from);
        if (filter.To is { } to) runs = runs.Where(run => run.StartedAt < to);
        if (!string.IsNullOrWhiteSpace(filter.AppVersion)) runs = runs.Where(run => run.AppVersion == filter.AppVersion.Trim());
        if (!string.IsNullOrWhiteSpace(filter.HardwareClass))
        {
            var hardwareClass = filter.HardwareClass.Trim();
            runs = runs.Where(run =>
                $"{run.CpuVendor ?? "other"}/{run.GpuVendor ?? "other"}" == hardwareClass ||
                (run.CpuVendor ?? "other") == hardwareClass);
        }

        if (!string.IsNullOrWhiteSpace(filter.WindowsBuild))
        {
            var windows = filter.WindowsBuild.Trim();
            runs = runs.Where(run => run.WindowsBuild == windows || run.WindowsVersion == windows);
        }

        if (!string.IsNullOrWhiteSpace(filter.Mode)) runs = runs.Where(run => run.Mode == filter.Mode.Trim());
        return runs;
    }
}
