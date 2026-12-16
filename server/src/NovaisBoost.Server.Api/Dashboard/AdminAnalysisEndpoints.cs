using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Server.Api.Security;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Dashboard;

public static class AdminAnalysisEndpoints
{
    private const int MaximumPageSize = 100;
    private const string WebhookSettingKey = "webhook_url_enc";

    public static IEndpointRouteBuilder MapAdminAnalysisEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/tweaks", GetTweaksAsync).WithName("GetAdminTweaks").WithSummary("Resume resultados por ajuste").Produces<TweakAnalysisResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/tweaks/{id}", GetTweakAsync).WithName("GetAdminTweak").WithSummary("Detalha motivos e ocorrências de um ajuste").Produces<TweakDetailResponse>().ProducesProblem(400).ProducesProblem(404);
        endpoints.MapGet("/api/diagnostics", GetDiagnosticsAsync).WithName("GetAdminDiagnostics").WithSummary("Resume regras de diagnóstico e evolução após a otimização").Produces<DiagnosticAnalysisResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/gain", GetGainAsync).WithName("GetAdminGain").WithSummary("Resume medições A/B e intervalos de confiança").Produces<GainAnalysisResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/errors", GetErrorsAsync).WithName("GetAdminErrors").WithSummary("Agrupa assinaturas de erro por etapa e versão").Produces<ErrorAnalysisResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/versions", GetVersionsAsync).WithName("GetAdminVersions").WithSummary("Compara a versão mais recente com a anterior").Produces<VersionComparisonResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/audit/findings", GetFindingsAsync).WithName("GetAdminFindings").WithSummary("Lista achados abertos e ações sugeridas").Produces<AuditFindingsResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/audit/export", GetFieldAuditExportAsync).WithName("GetFieldAuditExport").WithSummary("Exporta achados agregados como evidência de campo sem identificadores").Produces<FieldAuditExport>();

        endpoints.MapGet("/api/admin/beta-codes", GetBetaCodesAsync).WithName("GetAdminBetaCodes").Produces<BetaCodeListResponse>();
        endpoints.MapPost("/api/admin/beta-codes", CreateBetaCodeAsync).WithName("CreateAdminBetaCode").Accepts<CreateBetaCodeRequest>("application/json").Produces<CreatedBetaCodeResponse>(201).ProducesProblem(400);
        endpoints.MapPost("/api/admin/beta-codes/{id:guid}/revoke", RevokeBetaCodeAsync).WithName("RevokeAdminBetaCode").Produces(204).ProducesProblem(404);
        endpoints.MapGet("/api/admin/installations", GetAdminInstallationsAsync).WithName("GetAdminInstallationRecords").Produces<AdminInstallationPage>().ProducesProblem(400);
        endpoints.MapPost("/api/admin/installations/{id:guid}/revoke", RevokeInstallationAsync).WithName("RevokeAdminInstallation").Produces(204).ProducesProblem(404);
        endpoints.MapDelete("/api/admin/installations/{id:guid}", DeleteInstallationAsync).WithName("DeleteAdminInstallation").Produces(204).ProducesProblem(404);
        endpoints.MapGet("/api/admin/retention", GetRetentionAsync).WithName("GetAdminRetention").Produces<RetentionResponse>();
        endpoints.MapPut("/api/admin/retention", SetRetentionAsync).WithName("SetAdminRetention").Accepts<RetentionRequest>("application/json").Produces<RetentionResponse>().ProducesProblem(400);
        endpoints.MapGet("/api/admin/webhook", GetWebhookAsync).WithName("GetAdminWebhook").Produces<WebhookStatusResponse>();
        endpoints.MapPut("/api/admin/webhook", SetWebhookAsync).WithName("SetAdminWebhook").Accepts<WebhookRequest>("application/json").Produces<WebhookStatusResponse>().ProducesProblem(400).ProducesProblem(503);
        endpoints.MapGet("/api/admin/state", GetServerStateAsync).WithName("GetAdminServerState").Produces<ServerStateResponse>();
        endpoints.MapGet("/api/admin/audit-log", GetAuditLogAsync).WithName("GetAdminAuditLog").Produces<AuditLogPage>().ProducesProblem(400);
        return endpoints;
    }

    private static async Task<IResult> GetTweaksAsync(
        DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        string? q, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        if (q?.Length > 100) return BadRequest("search", "A busca excede 100 caracteres.");
        var runIds = ApplyFilters(database.Runs.AsNoTracking(), filter!).Select(run => run.Id);
        var query = database.RunTweaks.AsNoTracking().Where(tweak => runIds.Contains(tweak.RunId));
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(tweak => tweak.TweakId.Contains(q) || tweak.Name.Contains(q));
        var groupedItems = await query.GroupBy(tweak => new { tweak.TweakId, tweak.Name })
            .Select(group => new
            {
                group.Key.TweakId,
                group.Key.Name,
                Executions = group.Count(),
                AppliedVerified = group.Count(row => row.Status == "appliedVerified"),
                AppliedUnverified = group.Count(row => row.Status == "appliedUnverified"),
                AlreadySet = group.Count(row => row.Status == "alreadySet"),
                Skipped = group.Count(row => row.Status == "skipped" || row.Status == "pending"),
                Failed = group.Count(row => row.Status == "failed"),
                Reverted = group.Count(row => row.Status == "reverted")
            })
            .OrderByDescending(row => row.Failed)
            .ThenBy(row => row.Name)
            .Take(500)
            .ToArrayAsync(cancellationToken);
        var items = groupedItems.Select(row => new TweakSummary(
            row.TweakId,
            row.Name,
            row.Executions,
            row.AppliedVerified,
            row.AppliedUnverified,
            row.AlreadySet,
            row.Skipped,
            row.Failed,
            row.Reverted,
            row.Failed * 100d / row.Executions)).ToArray();
        return Results.Ok(new TweakAnalysisResponse(items));
    }

    private static async Task<IResult> GetTweakAsync(
        string id, DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!IsValidId(id)) return BadRequest("tweak_id", "O identificador do ajuste é inválido.");
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        var runIds = ApplyFilters(database.Runs.AsNoTracking(), filter!).Select(run => run.Id);
        var tweaks = database.RunTweaks.AsNoTracking().Where(row => row.TweakId == id && runIds.Contains(row.RunId));
        var total = await tweaks.CountAsync(cancellationToken);
        if (total == 0) return Results.NotFound();
        var reasonRows = await tweaks.Where(row => row.Status == "skipped" || row.Status == "pending" || row.Status == "failed")
            .GroupBy(row => new { row.Status, row.Reason })
            .Select(group => new { group.Key.Status, group.Key.Reason, Count = group.Count() })
            .OrderByDescending(row => row.Count).ThenBy(row => row.Reason)
            .ToArrayAsync(cancellationToken);
        var reasons = reasonRows.Select(row => new TweakReasonCount(row.Status, row.Reason, row.Count)).ToArray();
        var hardwareRows = await (from tweak in tweaks
            join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
            where tweak.Status == "failed"
            group tweak by new { run.CpuVendor, run.GpuVendor } into grouped
            select new
            {
                HardwareClass = (grouped.Key.CpuVendor ?? "other") + "/" + (grouped.Key.GpuVendor ?? "other"),
                Count = grouped.Count()
            }
            into row
            orderby row.Count descending
            select row).ToArrayAsync(cancellationToken);
        var byHardware = hardwareRows.Select(row => new TweakFailureBreakdown(row.HardwareClass, null, null, row.Count)).ToArray();
        var windowsRows = await (from tweak in tweaks
            join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
            where tweak.Status == "failed"
            group tweak by (run.WindowsBuild ?? run.WindowsVersion ?? "desconhecido") into grouped
            select new { WindowsBuild = grouped.Key, Count = grouped.Count() }
            into row
            orderby row.Count descending
            select row).ToArrayAsync(cancellationToken);
        var byWindows = windowsRows.Select(row => new TweakFailureBreakdown(null, row.WindowsBuild, null, row.Count)).ToArray();
        var versionRows = await (from tweak in tweaks
            join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
            where tweak.Status == "failed"
            group tweak by run.AppVersion into grouped
            select new { AppVersion = grouped.Key, Count = grouped.Count() }
            into row
            orderby row.Count descending
            select row).ToArrayAsync(cancellationToken);
        var byVersion = versionRows.Select(row => new TweakFailureBreakdown(null, null, row.AppVersion, row.Count)).ToArray();
        var recentRuns = await (from tweak in tweaks
                                join run in database.Runs.AsNoTracking() on tweak.RunId equals run.Id
                                orderby run.StartedAt descending, run.Id descending
                                select new TweakRunReference(run.Id, run.StartedAt, run.AppVersion, run.Mode, tweak.Status))
            .Take(20).ToArrayAsync(cancellationToken);
        var name = await tweaks.Select(row => row.Name).FirstAsync(cancellationToken);
        return Results.Ok(new TweakDetailResponse(id, name, total, reasons, byHardware, byWindows, byVersion, recentRuns));
    }

    private static async Task<IResult> GetDiagnosticsAsync(
        DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        var runIds = ApplyFilters(database.Runs.AsNoTracking(), filter!).Select(run => run.Id);
        var groupedItems = await database.RunProblems.AsNoTracking().Where(row => runIds.Contains(row.RunId))
            .GroupBy(row => new { row.RuleId, row.Title, row.Severity })
            .Select(group => new
            {
                group.Key.RuleId,
                group.Key.Title,
                group.Key.Severity,
                TriggeredBefore = group.Count(row => row.Phase == "before"),
                TriggeredAfter = group.Count(row => row.Phase == "after"),
                Resolved = group.Count(row => row.State == "resolved"),
                Persistent = group.Count(row => row.State == "continuing"),
                NewAfter = group.Count(row => row.State == "new")
            })
            .OrderByDescending(row => row.Persistent)
            .ThenByDescending(row => row.TriggeredBefore)
            .ThenBy(row => row.RuleId)
            .Take(500)
            .ToArrayAsync(cancellationToken);
        var items = groupedItems.Select(row => new DiagnosticSummary(
            row.RuleId, row.Title, row.Severity, row.TriggeredBefore, row.TriggeredAfter,
            row.Resolved, row.Persistent, row.NewAfter, 0, 0)).ToArray();
        var suspectCounts = await database.Alerts.AsNoTracking()
            .Where(row => row.ResolvedAt == null && row.Kind == "rule_suspect")
            .GroupBy(row => row.Key)
            .Select(group => new { RuleId = group.Key, Count = group.Count() })
            .ToDictionaryAsync(row => row.RuleId, row => row.Count, cancellationToken);
        var enriched = items.Select(row => row with
        {
            ResolutionPercent = row.TriggeredBefore == 0 ? 0 : row.Resolved * 100d / row.TriggeredBefore,
            SuspectCount = suspectCounts.GetValueOrDefault(row.RuleId)
        }).ToArray();
        return Results.Ok(new DiagnosticAnalysisResponse(enriched));
    }

    private static async Task<IResult> GetGainAsync(
        DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        var runs = ApplyFilters(database.Runs.AsNoTracking(), filter!);
        var runGain = await runs.Where(run => run.GainIndex != null)
            .GroupBy(run => new { run.CpuVendor, run.GpuVendor })
            .Select(group => new RunGainGroup(
                (group.Key.CpuVendor ?? "other") + "/" + (group.Key.GpuVendor ?? "other"),
                group.Count(), group.Average(row => row.GainIndex!.Value),
                group.Average(row => row.GainCiLow), group.Average(row => row.GainCiHigh)))
            .ToArrayAsync(cancellationToken);

        var community = database.CommunityResults.AsNoTracking().AsQueryable();
        if (filter!.From is { } start) community = community.Where(row => row.ReceivedAt >= start);
        if (filter.To is { } end) community = community.Where(row => row.ReceivedAt < end);
        if (filter.AppVersion is { } appVersion) community = community.Where(row => row.AppVersion == appVersion);
        if (filter.HardwareClass is { } hardware) community = community.Where(row => row.HwClass == hardware);
        if (filter.WindowsBuild is { } build) community = community.Where(row => row.WindowsBuild == build);
        var communityRows = await community.GroupBy(row => new { row.HwClass, row.Group, row.Game })
            .Select(group => new
            {
                group.Key.HwClass,
                group.Key.Group,
                group.Key.Game,
                Count = group.Count(),
                AverageFpsChange = group.Average(row => row.AverageFpsChange),
                AverageOnePercentLowChange = group.Average(row => row.OnePercentLowChange),
                AverageCiLow = group.Average(row => row.CiLowPercent),
                AverageCiHigh = group.Average(row => row.CiHighPercent),
                ProvenGainCount = group.Count(row => row.CiLowPercent > 0)
            })
            .OrderByDescending(row => row.Count)
            .Take(500)
            .ToArrayAsync(cancellationToken);
        var communityGroups = communityRows.Select(row => new CommunityGainGroup(
            row.HwClass, row.Group, row.Game, row.Count, row.AverageFpsChange,
            row.AverageOnePercentLowChange, row.AverageCiLow, row.AverageCiHigh, row.ProvenGainCount)).ToArray();
        return Results.Ok(new GainAnalysisResponse(runGain, communityGroups,
            communityGroups.Sum(row => row.Count - row.ProvenGainCount)));
    }

    private static async Task<IResult> GetErrorsAsync(
        DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        var runIds = ApplyFilters(database.Runs.AsNoTracking(), filter!).Select(run => run.Id);
        var runErrors = await (from error in database.RunErrors.AsNoTracking()
                               join run in database.Runs.AsNoTracking() on error.RunId equals run.Id
                               join installation in database.Installations.AsNoTracking() on run.InstallationId equals installation.Id
                               where runIds.Contains(run.Id)
                               group new { error, run, installation } by new { error.Signature, error.Type, error.Stage, run.AppVersion } into grouped
                               select new ErrorSignatureSummary(
                                   grouped.Key.Signature, grouped.Key.Type ?? "Erro de execução", grouped.Key.Stage,
                                   grouped.Key.AppVersion, grouped.Select(row => row.installation.Id).Distinct().Count(),
                                   grouped.Count(), grouped.Min(row => row.run.StartedAt), grouped.Max(row => row.run.StartedAt), "execução"))
            .ToArrayAsync(cancellationToken);
        var reports = database.ErrorReports.AsNoTracking().AsQueryable();
        if (filter!.From is { } start) reports = reports.Where(row => row.ReceivedAt >= start);
        if (filter.To is { } end) reports = reports.Where(row => row.ReceivedAt < end);
        if (filter.AppVersion is { } appVersion) reports = reports.Where(row => row.AppVersion == appVersion);
        if (filter.WindowsBuild is { } build) reports = reports.Where(row => row.WindowsBuild == build);
        var reportErrors = await reports.GroupBy(row => new { row.StackSignature, row.Type, row.AppVersion })
            .Select(group => new ErrorSignatureSummary(
                group.Key.StackSignature, group.Key.Type, "relatório de erro", group.Key.AppVersion,
                group.Select(row => row.InstallationId).Distinct().Count(), group.Count(),
                group.Min(row => row.ReceivedAt), group.Max(row => row.ReceivedAt), "relatório"))
            .ToArrayAsync(cancellationToken);
        var items = runErrors.Concat(reportErrors)
            .OrderByDescending(row => row.LastSeen)
            .ThenBy(row => row.Signature, StringComparer.Ordinal)
            .Take(1_000)
            .ToArray();
        return Results.Ok(new ErrorAnalysisResponse(items));
    }

    private static async Task<IResult> GetVersionsAsync(
        DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (!TryFilter(from, to, version, hw, windows, mode, out var filter, out var problem)) return problem!;
        var runs = ApplyFilters(database.Runs.AsNoTracking(), filter!);
        var versionRows = await runs.GroupBy(run => run.AppVersion)
            .Select(group => new
            {
                Version = group.Key,
                Runs = group.Count(),
                FirstRunAt = group.Min(row => row.StartedAt),
                LastRunAt = group.Max(row => row.StartedAt),
                Installations = group.Select(row => row.InstallationId).Distinct().Count(),
                FailedTweaks = group.Sum(run => database.RunTweaks.Count(tweak => tweak.RunId == run.Id && tweak.Status == "failed")),
                AppliedTweaks = group.Sum(run => database.RunTweaks.Count(tweak => tweak.RunId == run.Id &&
                    (tweak.Status == "appliedVerified" || tweak.Status == "appliedUnverified")))
            })
            .OrderByDescending(row => row.LastRunAt)
            .Take(20)
            .ToArrayAsync(cancellationToken);
        var summaries = versionRows.Select(row => new VersionSummary(
            row.Version, row.Runs, row.FirstRunAt, row.LastRunAt, row.Installations,
            row.FailedTweaks, row.AppliedTweaks)).ToArray();
        if (summaries.Length < 2) return Results.Ok(new VersionComparisonResponse(summaries, null));
        var current = summaries[0];
        var previous = summaries[1];
        var previousFailureRate = Percentage(previous.FailedTweaks, previous.FailedTweaks + previous.AppliedTweaks);
        var currentFailureRate = Percentage(current.FailedTweaks, current.FailedTweaks + current.AppliedTweaks);
        return Results.Ok(new VersionComparisonResponse(summaries,
            new VersionDifference(previous.Version, current.Version, currentFailureRate - previousFailureRate,
                current.Runs - previous.Runs, current.Installations - previous.Installations)));
    }

    private static async Task<IResult> GetFindingsAsync(
        string? severity, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (severity is not null && severity is not ("high" or "medium" or "low"))
            return BadRequest("severity", "A gravidade informada é inválida.");
        var query = database.Alerts.AsNoTracking().Where(row => row.ResolvedAt == null);
        if (severity is not null) query = query.Where(row => row.Severity == severity);
        var alerts = await query.OrderByDescending(row => row.OpenedAt).ThenBy(row => row.Id).Take(500).ToArrayAsync(cancellationToken);
        var result = alerts.Select(alert =>
        {
            using var details = JsonDocument.Parse(alert.Details);
            var root = details.RootElement.Clone();
            var evidence = TryGetProperty(root, "evidence") ?? root;
            var suggested = TryGetString(root, "suggestedAction") ?? SuggestedAction(alert.Kind);
            return new AuditFinding(alert.Id, alert.Kind, alert.Key, alert.Severity, alert.OpenedAt, alert.LastSeenAt, evidence, suggested);
        }).ToArray();
        return Results.Ok(new AuditFindingsResponse(result));
    }

    private static async Task<IResult> GetFieldAuditExportAsync(
        TimeProvider timeProvider, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var groupedFindings = await database.Alerts.AsNoTracking().Where(row => row.ResolvedAt == null)
            .GroupBy(row => new { row.Kind, row.Severity })
            .Select(group => new { group.Key.Kind, group.Key.Severity, Count = group.Count() })
            .OrderBy(row => row.Kind).ThenBy(row => row.Severity)
            .ToArrayAsync(cancellationToken);
        var groups = groupedFindings.Select(row => new FieldFindingCount(row.Kind, row.Severity, row.Count)).ToArray();
        return Results.Ok(new FieldAuditExport(1, "novais-server-field-audit", timeProvider.GetUtcNow(),
            groups.Sum(row => row.Count), groups));
    }

    private static async Task<IResult> GetBetaCodesAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var rows = await database.BetaCodes.AsNoTracking()
            .OrderByDescending(row => row.CreatedAt).ThenBy(row => row.Id)
            .Select(row => new BetaCodeSummary(row.Id, row.Label, row.CreatedAt, row.RevokedAt))
            .Take(500).ToArrayAsync(cancellationToken);
        return Results.Ok(new BetaCodeListResponse(rows));
    }

    private static async Task<IResult> CreateBetaCodeAsync(
        CreateBetaCodeRequest request, HttpContext context, NovaisBoostDbContext database,
        TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var label = request.Label?.Trim();
        if (string.IsNullOrEmpty(label) || label.Length > 100) return BadRequest("label", "O rótulo deve ter entre 1 e 100 caracteres.");
        var value = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var now = timeProvider.GetUtcNow();
        var row = new BetaCodeRecord
        {
            Id = Guid.NewGuid(),
            CodeHash = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value))),
            Label = label,
            CreatedAt = now
        };
        var session = GetSession(context);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        database.BetaCodes.Add(row);
        AddAudit(database, session, now, "beta_code.create", row.Id.ToString("D"), JsonSerializer.Serialize(new { label }));
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Created($"/api/admin/beta-codes/{row.Id:D}", new CreatedBetaCodeResponse(row.Id, label, value));
    }

    private static async Task<IResult> RevokeBetaCodeAsync(
        Guid id, HttpContext context, NovaisBoostDbContext database, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var row = await database.BetaCodes.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return Results.NotFound();
        if (row.RevokedAt is null)
        {
            var now = timeProvider.GetUtcNow();
            row.RevokedAt = now;
            AddAudit(database, GetSession(context), now, "beta_code.revoke", row.Id.ToString("D"), "{}");
            await database.SaveChangesAsync(cancellationToken);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> GetAdminInstallationsAsync(
        string? q, int? page, int? pageSize, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (page is < 0 or > 100_000 || pageSize is < 1 or > MaximumPageSize)
            return BadRequest("page", "A página deve ser não negativa e o tamanho deve ficar entre 1 e 100.");
        if (q?.Length > 100) return BadRequest("search", "A busca excede 100 caracteres.");
        var query = database.Installations.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(row => row.PcName.Contains(q) || row.HwClass.Contains(q));
        var total = await query.LongCountAsync(cancellationToken);
        var size = pageSize ?? 50;
        var items = await query.OrderByDescending(row => row.LastSeen).ThenBy(row => row.Id)
            .Skip((page ?? 0) * size).Take(size)
            .Select(row => new AdminInstallationSummary(row.Id, row.PcName, row.HwClass, row.AppVersion, row.FirstSeen, row.LastSeen, row.RevokedAt, row.Suspect))
            .ToArrayAsync(cancellationToken);
        return Results.Ok(new AdminInstallationPage(items, page ?? 0, size, total));
    }

    private static async Task<IResult> RevokeInstallationAsync(
        Guid id, HttpContext context, NovaisBoostDbContext database, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var row = await database.Installations.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return Results.NotFound();
        if (row.RevokedAt is null)
        {
            var now = timeProvider.GetUtcNow();
            row.RevokedAt = now;
            AddAudit(database, GetSession(context), now, "installation.revoke", id.ToString("D"), "{}");
            await database.SaveChangesAsync(cancellationToken);
        }
        return Results.NoContent();
    }

    private static async Task<IResult> DeleteInstallationAsync(
        Guid id, HttpContext context, NovaisBoostDbContext database, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var row = await database.Installations.SingleOrDefaultAsync(item => item.Id == id, cancellationToken);
        if (row is null) return Results.NotFound();
        var now = timeProvider.GetUtcNow();
        await database.Runs.Where(item => item.InstallationId == id).ExecuteDeleteAsync(cancellationToken);
        await database.ReportsRaw.Where(item => item.InstallationId == id).ExecuteDeleteAsync(cancellationToken);
        await database.ErrorReports.Where(item => item.InstallationId == id).ExecuteDeleteAsync(cancellationToken);
        await database.CommunityResults.Where(item => item.InstallationId == id).ExecuteDeleteAsync(cancellationToken);
        database.Installations.Remove(row);
        AddAudit(database, GetSession(context), now, "installation.delete", id.ToString("D"), "{\"source\":\"admin\"}");
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.NoContent();
    }

    private static async Task<IResult> GetRetentionAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var setting = await database.Settings.AsNoTracking().SingleOrDefaultAsync(row => row.Key == RetentionService.RetentionMonthsSettingKey, cancellationToken);
        var months = setting is null ? RetentionService.DefaultRetentionMonths : JsonSerializer.Deserialize<int>(setting.Value);
        return Results.Ok(new RetentionResponse(months, 1, 120));
    }

    private static async Task<IResult> SetRetentionAsync(
        RetentionRequest request, HttpContext context, NovaisBoostDbContext database, TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        if (request.Months is < 1 or > 120) return BadRequest("retention", "A retenção deve ficar entre 1 e 120 meses.");
        var now = timeProvider.GetUtcNow();
        var setting = await database.Settings.SingleOrDefaultAsync(row => row.Key == RetentionService.RetentionMonthsSettingKey, cancellationToken);
        var previous = setting is null ? RetentionService.DefaultRetentionMonths : JsonSerializer.Deserialize<int>(setting.Value);
        if (setting is null)
        {
            database.Settings.Add(new SettingRecord { Key = RetentionService.RetentionMonthsSettingKey, Value = JsonSerializer.Serialize(request.Months) });
        }
        else
        {
            setting.Value = JsonSerializer.Serialize(request.Months);
        }
        AddAudit(database, GetSession(context), now, "retention.configure", RetentionService.RetentionMonthsSettingKey,
            JsonSerializer.Serialize(new { previousMonths = previous, months = request.Months }));
        await database.SaveChangesAsync(cancellationToken);
        return Results.Ok(new RetentionResponse(request.Months, 1, 120));
    }

    private static async Task<IResult> GetWebhookAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var setting = await database.Settings.AsNoTracking().SingleOrDefaultAsync(row => row.Key == WebhookSettingKey, cancellationToken);
        if (setting is null) return Results.Ok(new WebhookStatusResponse(false, null));
        var value = JsonSerializer.Deserialize<string>(setting.Value);
        return Results.Ok(new WebhookStatusResponse(!string.IsNullOrEmpty(value), null));
    }

    private static async Task<IResult> SetWebhookAsync(
        WebhookRequest request, HttpContext context, NovaisBoostDbContext database, IConfiguration configuration,
        TimeProvider timeProvider, CancellationToken cancellationToken)
    {
        var raw = request.Url?.Trim();
        if (raw is { Length: > 2_048 }) return BadRequest("webhook_url", "A URL do webhook é muito longa.");
        string? protectedUrl = null;
        string? host = null;
        if (!string.IsNullOrEmpty(raw))
        {
            if (!IsAllowedWebhookUrl(raw, out var uri)) return BadRequest("webhook_url", "Use um webhook HTTPS válido do Discord ou Telegram.");
            var key = configuration["Webhook:EncryptionKey"];
            if (!HasEncryptionKey(key)) return Results.Problem(statusCode: StatusCodes.Status503ServiceUnavailable,
                type: "https://novais.invalid/problems/webhook_encryption_not_configured", title: "A chave local de proteção do webhook não está configurada.");
            var plaintext = Encoding.UTF8.GetBytes(raw);
            try { protectedUrl = TotpSecretProtector.Protect(plaintext, key); }
            finally { CryptographicOperations.ZeroMemory(plaintext); }
            host = uri!.Host;
        }

        var setting = await database.Settings.SingleOrDefaultAsync(row => row.Key == WebhookSettingKey, cancellationToken);
        if (string.IsNullOrEmpty(protectedUrl))
        {
            if (setting is not null) database.Settings.Remove(setting);
        }
        else if (setting is null)
        {
            database.Settings.Add(new SettingRecord { Key = WebhookSettingKey, Value = JsonSerializer.Serialize(protectedUrl) });
        }
        else
        {
            setting.Value = JsonSerializer.Serialize(protectedUrl);
        }

        var now = timeProvider.GetUtcNow();
        AddAudit(database, GetSession(context), now, "webhook.configure", null,
            JsonSerializer.Serialize(new { configured = protectedUrl is not null, host }));
        await database.SaveChangesAsync(cancellationToken);
        return Results.Ok(new WebhookStatusResponse(protectedUrl is not null, host));
    }

    private static async Task<IResult> GetServerStateAsync(NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        var databaseReady = await database.Database.CanConnectAsync(cancellationToken);
        if (!databaseReady) return Results.Ok(new ServerStateResponse(false, false, null, null, null));
        var latestSession = await database.ServerSessions.AsNoTracking().OrderByDescending(row => row.StartedAt).FirstOrDefaultAsync(cancellationToken);
        var disk = await database.Settings.AsNoTracking().SingleOrDefaultAsync(row => row.Key == "disk_usage_percent", cancellationToken);
        double? diskUsage = null;
        if (disk is not null && double.TryParse(disk.Value, CultureInfo.InvariantCulture, out var parsed) && parsed is >= 0 and <= 100) diskUsage = parsed;
        return Results.Ok(new ServerStateResponse(databaseReady, latestSession is { StoppedAt: null },
            latestSession?.StartedAt, latestSession?.BackupOk, diskUsage));
    }

    private static async Task<IResult> GetAuditLogAsync(
        int? page, int? pageSize, NovaisBoostDbContext database, CancellationToken cancellationToken)
    {
        if (page is < 0 or > 100_000 || pageSize is < 1 or > MaximumPageSize)
            return BadRequest("page", "A página deve ser não negativa e o tamanho deve ficar entre 1 e 100.");
        var total = await database.AuditLog.LongCountAsync(cancellationToken);
        var size = pageSize ?? 50;
        var items = await database.AuditLog.AsNoTracking().OrderByDescending(row => row.At).ThenByDescending(row => row.Id)
            .Skip((page ?? 0) * size).Take(size)
            .Select(row => new AuditLogSummary(row.Id, row.At, row.AdminId, row.Action, row.Target, row.Details))
            .ToArrayAsync(cancellationToken);
        return Results.Ok(new AuditLogPage(items, page ?? 0, size, total));
    }

    private static IQueryable<RunRecord> ApplyFilters(IQueryable<RunRecord> query, RunQueryFilter filter)
    {
        if (filter.From is { } from) query = query.Where(run => run.StartedAt >= from);
        if (filter.To is { } to) query = query.Where(run => run.StartedAt < to);
        if (filter.AppVersion is { } version) query = query.Where(run => run.AppVersion == version);
        if (filter.HardwareClass is { } hardware)
            query = query.Where(run => hardware == ((run.CpuVendor ?? "other") + "/" + (run.GpuVendor ?? "other")) || hardware == (run.CpuVendor ?? "other"));
        if (filter.WindowsBuild is { } windows) query = query.Where(run => run.WindowsBuild == windows || run.WindowsVersion == windows);
        if (filter.Mode is { } mode) query = query.Where(run => run.Mode == mode);
        return query;
    }

    private static bool TryFilter(DateOnly? from, DateOnly? to, string? version, string? hw, string? windows, string? mode,
        out RunQueryFilter? filter, out IResult? problem)
    {
        filter = null;
        problem = null;
        if (from is { } start && to is { } end && start > end || to == DateOnly.MaxValue)
        {
            problem = BadRequest("date_range", "O intervalo de datas é inválido.");
            return false;
        }
        var normalizedMode = string.IsNullOrWhiteSpace(mode) || mode == "all" ? null : mode;
        if (normalizedMode is not null && normalizedMode is not ("simulation" or "apply"))
        {
            problem = BadRequest("mode", "O modo informado é inválido.");
            return false;
        }
        string? Normalize(string? value) => string.IsNullOrWhiteSpace(value) || value == "all" ? null : value.Trim();
        var appVersion = Normalize(version);
        var hardware = Normalize(hw);
        var windowsBuild = Normalize(windows);
        if (appVersion?.Length > 64 || hardware?.Length > 32 || windowsBuild?.Length > 64)
        {
            problem = BadRequest("filter_length", "Um filtro excede o tamanho permitido.");
            return false;
        }
        filter = new RunQueryFilter(from?.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc),
            to?.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc), appVersion, hardware, windowsBuild, normalizedMode);
        return true;
    }

    private static bool IsValidId(string id) => id.Length is > 0 and <= 128 && id.All(character => char.IsAsciiLetterOrDigit(character) || character is '-' or '_' or '.');
    private static double Percentage(int numerator, int denominator) => denominator == 0 ? 0 : numerator * 100d / denominator;
    private static AdminSessionContext GetSession(HttpContext context) =>
        context.Items[AdminSessionMiddleware.SessionContextKey] as AdminSessionContext ?? throw new InvalidOperationException("An authenticated admin session is required.");

    private static void AddAudit(NovaisBoostDbContext database, AdminSessionContext session, DateTimeOffset now, string action, string? target, string details) =>
        database.AuditLog.Add(new AuditLogRecord { Id = Guid.NewGuid(), At = now, AdminId = session.AdminId, Action = action, Target = target, Details = details });

    private static bool IsAllowedWebhookUrl(string value, out Uri? uri)
    {
        uri = null;
        if (!Uri.TryCreate(value, UriKind.Absolute, out var parsed)
            || parsed.Scheme != Uri.UriSchemeHttps
            || !parsed.IsDefaultPort
            || !string.IsNullOrEmpty(parsed.UserInfo)
            || !string.IsNullOrEmpty(parsed.Query)
            || !string.IsNullOrEmpty(parsed.Fragment)
            || value.Contains('?')
            || value.Contains('#')) return false;

        var path = parsed.AbsolutePath;
        if (path.Contains('%', StringComparison.Ordinal)) return false;
        var segments = path.Split('/', StringSplitOptions.RemoveEmptyEntries);
        var discord = parsed.Host.Equals("discord.com", StringComparison.OrdinalIgnoreCase)
            && segments.Length == 4
            && segments[0] == "api"
            && segments[1] == "webhooks"
            && IsAsciiDigits(segments[2], 1, 25)
            && IsTokenSegment(segments[3], 8, 256, allowDot: true)
            && path == $"/api/webhooks/{segments[2]}/{segments[3]}";
        var telegram = parsed.Host.Equals("api.telegram.org", StringComparison.OrdinalIgnoreCase)
            && segments.Length == 2
            && segments[0].StartsWith("bot", StringComparison.Ordinal)
            && IsTelegramBotToken(segments[0].AsSpan(3))
            && segments[1] == "sendMessage"
            && path == $"/{segments[0]}/sendMessage";
        if (!discord && !telegram) return false;
        uri = parsed;
        return true;
    }

    private static bool IsTelegramBotToken(ReadOnlySpan<char> token)
    {
        var separator = token.IndexOf(':');
        return separator > 0
            && IsAsciiDigits(token[..separator], 1, 20)
            && IsTokenSegment(token[(separator + 1)..], 20, 128, allowDot: false);
    }

    private static bool IsAsciiDigits(ReadOnlySpan<char> value, int minimumLength, int maximumLength) =>
        value.Length >= minimumLength && value.Length <= maximumLength && value.IndexOfAnyExceptInRange('0', '9') < 0;

    private static bool IsTokenSegment(ReadOnlySpan<char> value, int minimumLength, int maximumLength, bool allowDot)
    {
        if (value.Length < minimumLength || value.Length > maximumLength) return false;
        foreach (var character in value)
        {
            if (char.IsAsciiLetterOrDigit(character) || character is '_' or '-' || allowDot && character == '.') continue;
            return false;
        }
        return true;
    }

    private static bool HasEncryptionKey(string? key)
    {
        if (string.IsNullOrWhiteSpace(key)) return false;
        try { return Convert.FromBase64String(key).Length == 32; }
        catch (FormatException) { return false; }
    }

    private static JsonElement? TryGetProperty(JsonElement element, string name) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(name, out var value) ? value : null;
    private static string? TryGetString(JsonElement element, string name) =>
        TryGetProperty(element, name) is { ValueKind: JsonValueKind.String } value ? value.GetString() : null;
    private static string SuggestedAction(string kind) => kind switch
    {
        "tweak_failure_multi_pc" => "Reproduzir o ajuste no laboratório e abrir um BUG se a falha for confirmada.",
        "tweak_unverified" => "Conferir a reversão e coletar evidência de leitura do valor.",
        "version_regression" => "Comparar a versão atual com a anterior e investigar a mudança.",
        "new_error_signature" or "error_spike" => "Revisar a assinatura redigida e reproduzir o erro.",
        "rule_persistent" or "rule_suspect" => "Revisar o diagnóstico e a evidência das execuções associadas.",
        "gain_negative" => "Revisar os ensaios A/B antes de alterar qualquer recomendação.",
        "installation_suspect" => "Revisar os limites e as validações da instalação.",
        "server_backup_stale" => "Executar o backup e conferir o teste de restauração.",
        "server_disk" => "Liberar espaço com o procedimento de operação documentado.",
        _ => "Revisar a evidência e registrar a ação tomada."
    };
    private static IResult BadRequest(string code, string title) => Results.Problem(statusCode: 400, type: $"https://novais.invalid/problems/{code}", title: title);
}

public sealed record TweakAnalysisResponse(IReadOnlyList<TweakSummary> Items);
public sealed record TweakSummary(string TweakId, string Name, int Executions, int AppliedVerified, int AppliedUnverified, int AlreadySet, int Skipped, int Failed, int Reverted, double FailureRatePercent);
public sealed record TweakReasonCount(string? Status, string? Reason, int Count);
public sealed record TweakFailureBreakdown(string? HardwareClass, string? WindowsBuild, string? AppVersion, int Count);
public sealed record TweakRunReference(Guid Id, DateTimeOffset StartedAt, string AppVersion, string Mode, string Status);
public sealed record TweakDetailResponse(string TweakId, string Name, int Executions, IReadOnlyList<TweakReasonCount> Reasons, IReadOnlyList<TweakFailureBreakdown> FailuresByHardware, IReadOnlyList<TweakFailureBreakdown> FailuresByWindows, IReadOnlyList<TweakFailureBreakdown> FailuresByVersion, IReadOnlyList<TweakRunReference> RecentRuns);
public sealed record DiagnosticAnalysisResponse(IReadOnlyList<DiagnosticSummary> Items);
public sealed record DiagnosticSummary(string RuleId, string Title, string Severity, int TriggeredBefore, int TriggeredAfter, int Resolved, int Persistent, int NewAfter, double ResolutionPercent, int SuspectCount);
public sealed record RunGainGroup(string HardwareClass, int Count, double AverageGainIndex, double? AverageCiLow, double? AverageCiHigh);
public sealed record CommunityGainGroup(string HardwareClass, string Group, string Game, int Count, double AverageFpsChange, double AverageOnePercentLowChange, double AverageCiLow, double AverageCiHigh, int ProvenGainCount);
public sealed record GainAnalysisResponse(IReadOnlyList<RunGainGroup> Runs, IReadOnlyList<CommunityGainGroup> Community, int AbWithoutProvenGain);
public sealed record ErrorAnalysisResponse(IReadOnlyList<ErrorSignatureSummary> Items);
public sealed record ErrorSignatureSummary(string Signature, string Type, string Stage, string AppVersion, int Installations, int Occurrences, DateTimeOffset FirstSeen, DateTimeOffset LastSeen, string Source);
public sealed record VersionSummary(string Version, int Runs, DateTimeOffset FirstRunAt, DateTimeOffset LastRunAt, int Installations, int FailedTweaks, int AppliedTweaks);
public sealed record VersionDifference(string PreviousVersion, string CurrentVersion, double FailureRateDifferencePercent, int RunCountDifference, int InstallationCountDifference);
public sealed record VersionComparisonResponse(IReadOnlyList<VersionSummary> Versions, VersionDifference? LatestDifference);
public sealed record AuditFinding(Guid Id, string Kind, string Key, string Severity, DateTimeOffset OpenedAt, DateTimeOffset LastSeenAt, JsonElement Evidence, string SuggestedAction);
public sealed record AuditFindingsResponse(IReadOnlyList<AuditFinding> Items);
public sealed record FieldFindingCount(string Kind, string Severity, int Count);
public sealed record FieldAuditExport(int SchemaVersion, string Source, DateTimeOffset ExportedAtUtc, int OpenFindingCount, IReadOnlyList<FieldFindingCount> Findings);
public sealed record CreateBetaCodeRequest(string? Label);
public sealed record CreatedBetaCodeResponse(Guid Id, string Label, string Code);
public sealed record BetaCodeSummary(Guid Id, string Label, DateTimeOffset CreatedAt, DateTimeOffset? RevokedAt);
public sealed record BetaCodeListResponse(IReadOnlyList<BetaCodeSummary> Items);
public sealed record AdminInstallationSummary(Guid Id, string PcName, string HardwareClass, string AppVersion, DateTimeOffset FirstSeen, DateTimeOffset LastSeen, DateTimeOffset? RevokedAt, bool Suspect);
public sealed record AdminInstallationPage(IReadOnlyList<AdminInstallationSummary> Items, int Page, int PageSize, long TotalCount);
public sealed record RetentionRequest(int Months);
public sealed record RetentionResponse(int Months, int MinimumMonths, int MaximumMonths);
public sealed record WebhookRequest(string? Url);
public sealed record WebhookStatusResponse(bool Configured, string? Host);
public sealed record ServerStateResponse(bool DatabaseReady, bool SessionActive, DateTimeOffset? SessionStartedAt, bool? LatestBackupOk, double? DiskUsagePercent);
public sealed record AuditLogSummary(Guid Id, DateTimeOffset At, Guid? AdminId, string Action, string? Target, string Details);
public sealed record AuditLogPage(IReadOnlyList<AuditLogSummary> Items, int Page, int PageSize, long TotalCount);
