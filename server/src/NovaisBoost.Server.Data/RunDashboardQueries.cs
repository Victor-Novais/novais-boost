using System.Data;
using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using NpgsqlTypes;

namespace NovaisBoost.Server.Data;

public sealed record RunQueryFilter(
    DateTimeOffset? From = null,
    DateTimeOffset? To = null,
    string? AppVersion = null,
    string? HardwareClass = null,
    string? WindowsBuild = null,
    string? Mode = null,
    string? Search = null,
    Guid? InstallationId = null,
    Guid? RunId = null);

public sealed record RunDashboardRow(
    Guid Id,
    Guid InstallationId,
    DateTimeOffset StartedAt,
    DateTimeOffset ReceivedAt,
    string PcName,
    string AppVersion,
    string Mode,
    string? Level,
    string HardwareClass,
    string? Cpu,
    string? Gpu,
    string? WindowsVersion,
    string? WindowsBuild,
    int? HealthBefore,
    int? HealthAfter,
    double? GainIndex,
    int AppliedTweaks,
    int TweakCount,
    int FailedTweaks);

public sealed record RunDashboardPage(IReadOnlyList<RunDashboardRow> Items, string? NextCursor, long TotalCount);

public readonly record struct RunPageCursor(DateTimeOffset StartedAt, Guid Id)
{
    public string Encode()
    {
        var payload = string.Create(CultureInfo.InvariantCulture, $"1|{StartedAt.ToUniversalTime().Ticks}|{Id:N}");
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(payload)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public static bool TryDecode(string? value, out RunPageCursor cursor)
    {
        cursor = default;
        if (string.IsNullOrWhiteSpace(value) || value.Length > 128 ||
            value.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '-' or '_')))
        {
            return false;
        }

        try
        {
            var decoded = Encoding.UTF8.GetString(Convert.FromBase64String(value.Replace('-', '+').Replace('_', '/') +
                new string('=', (4 - value.Length % 4) % 4)));
            var parts = decoded.Split('|');
            if (parts.Length != 3 || parts[0] != "1" ||
                !long.TryParse(parts[1], NumberStyles.None, CultureInfo.InvariantCulture, out var ticks) ||
                ticks < DateTimeOffset.MinValue.Ticks || ticks > DateTimeOffset.MaxValue.Ticks ||
                !Guid.TryParseExact(parts[2], "N", out var id) || id == Guid.Empty)
            {
                return false;
            }

            cursor = new RunPageCursor(new DateTimeOffset(ticks, TimeSpan.Zero), id);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentOutOfRangeException)
        {
            return false;
        }
    }
}

public sealed class RunDashboardQueries
{
    private const int MaximumPageSize = 100;

    public static async Task<RunDashboardPage> GetPageAsync(
        NovaisBoostDbContext database,
        RunQueryFilter filter,
        string? cursor,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(database);
        ArgumentNullException.ThrowIfNull(filter);
        if (pageSize is < 1 or > MaximumPageSize)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), $"Page size must be between 1 and {MaximumPageSize}.");
        }

        if (filter.AppVersion?.Length > 64 || filter.HardwareClass?.Length > 32 || filter.WindowsBuild?.Length > 64 ||
            filter.Mode?.Length > 32 || filter.Search?.Length > 100)
        {
            throw new ArgumentException("A run query filter exceeds its maximum length.", nameof(filter));
        }

        RunPageCursor? decodedCursor = null;
        if (cursor is not null)
        {
            if (!RunPageCursor.TryDecode(cursor, out var parsedCursor))
            {
                throw new ArgumentException("The run cursor is invalid.", nameof(cursor));
            }

            decodedCursor = parsedCursor;
        }

        var connection = database.Database.GetDbConnection();
        var openedHere = connection.State != ConnectionState.Open;
        if (openedHere)
        {
            await connection.OpenAsync(cancellationToken);
        }

        try
        {
            await using var countCommand = connection.CreateCommand();
            countCommand.CommandText = """
                SELECT COUNT(*)
                FROM runs AS r
                INNER JOIN installations AS i ON i.id = r.installation_id
                WHERE (@from_utc IS NULL OR r.started_at >= @from_utc)
                  AND (@to_utc IS NULL OR r.started_at < @to_utc)
                  AND (@app_version IS NULL OR r.app_version = @app_version)
                  AND (@hardware_class IS NULL OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other') || '/' || COALESCE(r.gpu_vendor, 'other') OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other'))
                  AND (@windows_build IS NULL OR r.windows_build = @windows_build OR r.windows_version = @windows_build)
                  AND (@mode IS NULL OR r.mode = @mode)
                  AND (@search IS NULL OR i.pc_name ILIKE '%' || @search || '%' OR
                       COALESCE(r.cpu, '') ILIKE '%' || @search || '%' OR
                       COALESCE(r.gpu, '') ILIKE '%' || @search || '%' OR
                       r.app_version ILIKE '%' || @search || '%')
                  AND (@installation_id IS NULL OR r.installation_id = @installation_id)
                  AND (@run_id IS NULL OR r.id = @run_id)
                """;
            AddTimestamp(countCommand, "from_utc", filter.From);
            AddTimestamp(countCommand, "to_utc", filter.To);
            AddText(countCommand, "app_version", Normalize(filter.AppVersion));
            AddText(countCommand, "hardware_class", Normalize(filter.HardwareClass));
            AddText(countCommand, "windows_build", Normalize(filter.WindowsBuild));
            AddText(countCommand, "mode", Normalize(filter.Mode));
            AddText(countCommand, "search", Normalize(filter.Search));
            countCommand.Parameters.Add(new NpgsqlParameter<Guid?>("installation_id", NpgsqlDbType.Uuid) { TypedValue = filter.InstallationId });
            countCommand.Parameters.Add(new NpgsqlParameter<Guid?>("run_id", NpgsqlDbType.Uuid) { TypedValue = filter.RunId });
            var totalCount = Convert.ToInt64(await countCommand.ExecuteScalarAsync(cancellationToken), CultureInfo.InvariantCulture);

            await using var command = connection.CreateCommand();
            command.CommandText = """
                SELECT r.id,
                       r.installation_id,
                       r.started_at,
                       raw.received_at,
                       i.pc_name,
                       r.app_version,
                       r.mode,
                       r.level,
                       COALESCE(r.cpu_vendor, 'other') || '/' || COALESCE(r.gpu_vendor, 'other') AS hardware_class,
                       r.cpu,
                       r.gpu,
                       r.windows_version,
                       r.windows_build,
                       r.health_before,
                       r.health_after,
                       r.gain_index,
                       COUNT(t.id) FILTER (WHERE t.status IN ('appliedVerified', 'appliedUnverified'))::integer AS applied_tweaks,
                       COUNT(t.id)::integer AS tweak_count,
                       COUNT(t.id) FILTER (WHERE t.status = 'failed')::integer AS failed_tweaks
                FROM runs AS r
                INNER JOIN installations AS i ON i.id = r.installation_id
                INNER JOIN reports_raw AS raw ON raw.id = r.report_id
                LEFT JOIN run_tweaks AS t ON t.run_id = r.id
                WHERE (@from_utc IS NULL OR r.started_at >= @from_utc)
                  AND (@to_utc IS NULL OR r.started_at < @to_utc)
                  AND (@app_version IS NULL OR r.app_version = @app_version)
                  AND (@hardware_class IS NULL OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other') || '/' || COALESCE(r.gpu_vendor, 'other') OR
                       @hardware_class = COALESCE(r.cpu_vendor, 'other'))
                  AND (@windows_build IS NULL OR r.windows_build = @windows_build OR r.windows_version = @windows_build)
                  AND (@mode IS NULL OR r.mode = @mode)
                  AND (@search IS NULL OR i.pc_name ILIKE '%' || @search || '%' OR
                       COALESCE(r.cpu, '') ILIKE '%' || @search || '%' OR
                       COALESCE(r.gpu, '') ILIKE '%' || @search || '%' OR
                       r.app_version ILIKE '%' || @search || '%')
                  AND (@installation_id IS NULL OR r.installation_id = @installation_id)
                  AND (@run_id IS NULL OR r.id = @run_id)
                  AND (@has_cursor = FALSE OR r.started_at < @cursor_started_at OR
                       (r.started_at = @cursor_started_at AND r.id < @cursor_id))
                GROUP BY r.id, raw.received_at, i.pc_name
                ORDER BY r.started_at DESC, r.id DESC
                LIMIT @limit
                """;
            AddTimestamp(command, "from_utc", filter.From);
            AddTimestamp(command, "to_utc", filter.To);
            AddText(command, "app_version", Normalize(filter.AppVersion));
            AddText(command, "hardware_class", Normalize(filter.HardwareClass));
            AddText(command, "windows_build", Normalize(filter.WindowsBuild));
            AddText(command, "mode", Normalize(filter.Mode));
            AddText(command, "search", Normalize(filter.Search));
            command.Parameters.Add(new NpgsqlParameter<Guid?>("installation_id", NpgsqlDbType.Uuid) { TypedValue = filter.InstallationId });
            command.Parameters.Add(new NpgsqlParameter<Guid?>("run_id", NpgsqlDbType.Uuid) { TypedValue = filter.RunId });
            command.Parameters.Add(new NpgsqlParameter<bool>("has_cursor", NpgsqlDbType.Boolean) { TypedValue = decodedCursor is not null });
            AddTimestamp(command, "cursor_started_at", decodedCursor?.StartedAt);
            command.Parameters.Add(new NpgsqlParameter<Guid>("cursor_id", NpgsqlDbType.Uuid)
            {
                TypedValue = decodedCursor?.Id ?? Guid.Empty
            });
            command.Parameters.Add(new NpgsqlParameter<int>("limit", NpgsqlDbType.Integer) { TypedValue = pageSize + 1 });

            await using var reader = await command.ExecuteReaderAsync(cancellationToken);
            var items = new List<RunDashboardRow>(pageSize + 1);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(new RunDashboardRow(
                    reader.GetGuid(0),
                    reader.GetGuid(1),
                    reader.GetFieldValue<DateTimeOffset>(2),
                    reader.GetFieldValue<DateTimeOffset>(3),
                    reader.GetString(4),
                    reader.GetString(5),
                    reader.GetString(6),
                    reader.IsDBNull(7) ? null : reader.GetString(7),
                    reader.GetString(8),
                    reader.IsDBNull(9) ? null : reader.GetString(9),
                    reader.IsDBNull(10) ? null : reader.GetString(10),
                    reader.IsDBNull(11) ? null : reader.GetString(11),
                    reader.IsDBNull(12) ? null : reader.GetString(12),
                    reader.IsDBNull(13) ? null : reader.GetInt32(13),
                    reader.IsDBNull(14) ? null : reader.GetInt32(14),
                    reader.IsDBNull(15) ? null : reader.GetDouble(15),
                    reader.GetInt32(16),
                    reader.GetInt32(17),
                    reader.GetInt32(18)));
            }

            var hasMore = items.Count > pageSize;
            if (hasMore)
            {
                items.RemoveAt(items.Count - 1);
            }

            var nextCursor = hasMore && items.Count > 0
                ? new RunPageCursor(items[^1].StartedAt, items[^1].Id).Encode()
                : null;
            return new RunDashboardPage(items, nextCursor, totalCount);
        }
        finally
        {
            if (openedHere)
            {
                await connection.CloseAsync();
            }
        }
    }

    private static void AddTimestamp(System.Data.Common.DbCommand command, string name, DateTimeOffset? value) =>
        command.Parameters.Add(new NpgsqlParameter<DateTimeOffset?>(name, NpgsqlDbType.TimestampTz)
        {
            TypedValue = value?.ToUniversalTime()
        });

    private static void AddText(System.Data.Common.DbCommand command, string name, string? value) =>
        command.Parameters.Add(new NpgsqlParameter<string?>(name, NpgsqlDbType.Text) { TypedValue = value });

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
