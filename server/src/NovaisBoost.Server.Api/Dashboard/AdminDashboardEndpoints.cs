using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Dashboard;

public static class AdminDashboardEndpoints
{
    public static IEndpointRouteBuilder MapAdminDashboardEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/overview", GetOverviewAsync)
            .WithName("GetAdminOverview")
            .WithSummary("Retorna indicadores e atividade dos relatórios")
            .Produces<AdminOverviewResponse>()
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/runs", GetRunsAsync)
            .WithName("GetAdminRuns")
            .WithSummary("Consulta execuções com filtros e cursor")
            .Produces<RunDashboardPage>()
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/runs/{id:guid}", GetRunAsync)
            .WithName("GetAdminRun")
            .WithSummary("Consulta uma execução e seu relatório redigido")
            .Produces<AdminRunDetailResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status404NotFound, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/runs/{id:guid}/raw", GetRawRunAsync)
            .WithName("GetAdminRunRaw")
            .WithSummary("Consulta o JSON redigido recebido para a execução")
            .Produces<JsonElement>()
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status404NotFound, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/installations", GetInstallationsAsync)
            .WithName("GetAdminInstallations")
            .WithSummary("Consulta PCs com relatórios no recorte atual")
            .Produces<InstallationDashboardPage>()
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/installations/{id:guid}", GetInstallationAsync)
            .WithName("GetAdminInstallation")
            .WithSummary("Consulta os dados registrados de um PC")
            .Produces<InstallationDashboardRow>()
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status404NotFound, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        endpoints.MapGet("/api/filter-options", GetFilterOptionsAsync)
            .WithName("GetAdminFilterOptions")
            .WithSummary("Retorna opções presentes nos relatórios recebidos")
            .Produces<AdminFilterOptionsResponse>()
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");

        return endpoints;
    }

    private static async Task<IResult> GetOverviewAsync(
        DateOnly? from,
        DateOnly? to,
        string? version,
        string? hw,
        string? windows,
        string? mode,
        NovaisBoostDbContext database,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (!TryCreateFilter(from, to, version, hw, windows, mode, null, out var filter, out var problem)) return problem!;
        var stats = await DashboardOverviewQueries.GetAsync(database, filter!, timeProvider.GetUtcNow(), cancellationToken);
        var alerts = await database.Alerts.AsNoTracking()
            .Where(alert => alert.ResolvedAt == null)
            .OrderByDescending(alert => alert.OpenedAt)
            .ThenBy(alert => alert.Id)
            .Take(10)
            .Select(alert => new AdminAlertResponse(alert.Id, alert.Kind, alert.Key, alert.Severity, alert.OpenedAt, alert.Details))
            .ToArrayAsync(cancellationToken);

        return Results.Ok(new AdminOverviewResponse(stats, alerts));
    }

    private static async Task<IResult> GetRunsAsync(
        DateOnly? from,
        DateOnly? to,
        string? version,
        string? hw,
        string? windows,
        string? mode,
        string? q,
        Guid? installationId,
        string? cursor,
        int? pageSize,
        NovaisBoostDbContext database,
        CancellationToken cancellationToken)
    {
        if (!TryCreateFilter(from, to, version, hw, windows, mode, q, out var filter, out var problem)) return problem!;
        if (installationId == Guid.Empty) return BadRequest("installationId", "O identificador do PC é inválido.");
        if (pageSize is < 1 or > 100) return BadRequest("page_size", "O tamanho da página deve ficar entre 1 e 100.");
        if (cursor?.Length > 128) return BadRequest("cursor", "O cursor excede o tamanho permitido.");
        var query = filter! with { InstallationId = installationId };
        try
        {
            return Results.Ok(await RunDashboardQueries.GetPageAsync(database, query, cursor, pageSize ?? 50, cancellationToken));
        }
        catch (ArgumentException)
        {
            return BadRequest("cursor", "O cursor ou os filtros da consulta são inválidos.");
        }
    }

    private static async Task<IResult> GetRunAsync(Guid id, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var row = await RunDashboardQueries.GetPageAsync(database, new RunQueryFilter(RunId: id), null, 1, cancellationToken);
        if (row.Items.Count == 0) return Results.NotFound();
        var reportId = await database.Runs.AsNoTracking()
            .Where(run => run.Id == id)
            .Select(run => (Guid?)run.ReportId)
            .SingleOrDefaultAsync(cancellationToken);
        if (reportId is null) return Results.NotFound();
        var body = await database.ReportsRaw.AsNoTracking()
            .Where(report => report.Id == reportId.Value)
            .Select(report => report.Body)
            .SingleOrDefaultAsync(cancellationToken);
        if (body is null) return Results.NotFound();
        using var document = JsonDocument.Parse(body);
        return Results.Ok(new AdminRunDetailResponse(row.Items[0], document.RootElement.Clone()));
    }

    private static async Task<IResult> GetRawRunAsync(Guid id, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var reportId = await database.Runs.AsNoTracking()
            .Where(run => run.Id == id)
            .Select(run => (Guid?)run.ReportId)
            .SingleOrDefaultAsync(cancellationToken);
        if (reportId is null) return Results.NotFound();
        var body = await database.ReportsRaw.AsNoTracking()
            .Where(report => report.Id == reportId.Value)
            .Select(report => report.Body)
            .SingleOrDefaultAsync(cancellationToken);
        if (body is null) return Results.NotFound();
        using var document = JsonDocument.Parse(body);
        return Results.Json(document.RootElement.Clone());
    }

    private static async Task<IResult> GetInstallationsAsync(
        DateOnly? from,
        DateOnly? to,
        string? version,
        string? hw,
        string? windows,
        string? mode,
        string? q,
        int? page,
        int? pageSize,
        NovaisBoostDbContext database,
        CancellationToken cancellationToken)
    {
        if (!TryCreateFilter(from, to, version, hw, windows, mode, q, out var filter, out var problem)) return problem!;
        if (page is < 0 or > 100_000) return BadRequest("page", "A página informada é inválida.");
        if (pageSize is < 1 or > 100) return BadRequest("page_size", "O tamanho da página deve ficar entre 1 e 100.");
        try
        {
            return Results.Ok(await InstallationDashboardQueries.GetPageAsync(database, filter!, page ?? 0, pageSize ?? 50, cancellationToken));
        }
        catch (ArgumentOutOfRangeException)
        {
            return BadRequest("page", "A página excede o intervalo permitido.");
        }
    }

    private static async Task<IResult> GetInstallationAsync(Guid id, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var installation = await InstallationDashboardQueries.GetByIdAsync(database, id, cancellationToken);
        return installation is null ? Results.NotFound() : Results.Ok(installation);
    }

    private static async Task<IResult> GetFilterOptionsAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var versions = await database.Runs.AsNoTracking().Select(run => run.AppVersion).Distinct().Order().Take(100).ToArrayAsync(cancellationToken);
        var hardware = await database.Runs.AsNoTracking()
            .Select(run => (run.CpuVendor ?? "other") + "/" + (run.GpuVendor ?? "other"))
            .Distinct().Order().Take(100).ToArrayAsync(cancellationToken);
        var windows = await database.Runs.AsNoTracking()
            .Where(run => run.WindowsBuild != null)
            .Select(run => run.WindowsBuild!)
            .Distinct().Order().Take(100).ToArrayAsync(cancellationToken);
        return Results.Ok(new AdminFilterOptionsResponse(versions, hardware, windows));
    }

    private static bool TryCreateFilter(
        DateOnly? from,
        DateOnly? to,
        string? version,
        string? hw,
        string? windows,
        string? mode,
        string? search,
        out RunQueryFilter? filter,
        out IResult? problem)
    {
        filter = null;
        problem = null;
        if (from is { } start && to is { } end && start > end)
        {
            problem = BadRequest("date_range", "A data inicial deve ser anterior ou igual à data final.");
            return false;
        }

        if (to == DateOnly.MaxValue)
        {
            problem = BadRequest("date_range", "A data final excede o intervalo permitido.");
            return false;
        }

        var normalizedMode = string.IsNullOrWhiteSpace(mode) || mode == "all" ? null : mode;
        if (normalizedMode is not null && normalizedMode is not ("simulation" or "apply"))
        {
            problem = BadRequest("mode", "O modo informado é inválido.");
            return false;
        }

        var normalizedSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        if (normalizedSearch?.Length > 100)
        {
            problem = BadRequest("search", "A busca excede 100 caracteres.");
            return false;
        }

        filter = new RunQueryFilter(
            From: from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            To: to?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            AppVersion: Normalize(version),
            HardwareClass: Normalize(hw),
            WindowsBuild: Normalize(windows),
            Mode: normalizedMode,
            Search: normalizedSearch);

        if (filter.AppVersion?.Length > 64 || filter.HardwareClass?.Length > 32 || filter.WindowsBuild?.Length > 64)
        {
            problem = BadRequest("filter_length", "Um filtro excede o tamanho permitido.");
            filter = null;
            return false;
        }

        return true;
    }

    private static string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) || value == "all" ? null : value.Trim();

    private static IResult BadRequest(string code, string title) => Results.Problem(
        statusCode: StatusCodes.Status400BadRequest,
        type: $"https://novais.invalid/problems/{code}",
        title: title);
}

public sealed record AdminOverviewResponse(DashboardOverviewStatistics Statistics, IReadOnlyList<AdminAlertResponse> Alerts);
public sealed record AdminAlertResponse(Guid Id, string Kind, string Key, string Severity, DateTimeOffset OpenedAt, string Details);
public sealed record AdminRunDetailResponse(RunDashboardRow Run, JsonElement Report);
public sealed record AdminFilterOptionsResponse(IReadOnlyList<string> Versions, IReadOnlyList<string> Hardware, IReadOnlyList<string> Windows);
