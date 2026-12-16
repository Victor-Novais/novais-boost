using System.Net.Http;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>Opt-in community client backed by the beta server's anonymous community endpoints.</summary>
internal static class CommunityClient
{
    public static string? Configured(AppSettings settings)
    {
        var endpoint = settings.BetaOrDefault.Endpoint;
        return !BetaInvitation.IsValidEndpoint(endpoint) || BetaInvitation.IsLegacyAppsScriptEndpoint(endpoint)
            ? null : endpoint!.TrimEnd('/');
    }

    private static string? Endpoint(AppServices app)
    {
        var settings = app.Settings;
        var server = Configured(settings);
        return settings.CommunityOrDefault.Enabled &&
            string.Equals(settings.CommunityOrDefault.Endpoint, server, StringComparison.Ordinal) ? server : null;
    }

    public static void Send(AppServices app, IReadOnlyList<LocalEvidenceEntry> entries, HttpMessageHandler? transport = null,
        BetaInstallationTokenStore? tokenStore = null)
    {
        if (Endpoint(app) is not { } endpoint || entries.Count == 0)
            return;
        try
        {
            var result = Community.Build(app.Pc, entries, Program.Version);
            ReportServerClient.SendCommunityResults(app.Settings, [result], transport, tokenStore, app.Log);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or ArgumentException)
        {
            app.Log.Info($"Base anônima: envio não concluído ({error.Message}).");
        }
    }

    public static IReadOnlyDictionary<string, CommunityEvidence> Query(AppServices app, HttpMessageHandler? transport = null)
    {
        if (Endpoint(app) is not { } endpoint)
            return new Dictionary<string, CommunityEvidence>();
        try
        {
            var gpu = app.Pc.Gpus.FirstOrDefault(item => item.IsDiscrete) ?? (app.Pc.Gpus.Count > 0 ? app.Pc.Gpus[0] : null);
            var url = $"{endpoint}/v1/community/evidence?cpu={Uri.EscapeDataString(Community.Model(app.Pc.Cpu?.Name))}&gpu={Uri.EscapeDataString(Community.Model(gpu?.Name))}";
            using var http = Client(transport);
            return Community.ParseEvidence(http.GetStringAsync(url).GetAwaiter().GetResult())
                .GroupBy(item => item.Tweak, StringComparer.Ordinal).ToDictionary(group => group.Key, group => group.First(), StringComparer.Ordinal);
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            app.Log.Info($"Base anônima: consulta não concluída ({error.Message}).");
            return new Dictionary<string, CommunityEvidence>();
        }
    }

    public static IReadOnlyList<CommunityClassSummary> QueryClassEvidence(AppServices app, HttpMessageHandler? transport = null)
    {
        if (Endpoint(app) is not { } endpoint)
            return [];
        try
        {
            using var http = Client(transport);
            var summaries = Community.ParseClassSummaries(http.GetStringAsync($"{endpoint}/v1/community/summary").GetAwaiter().GetResult());
            var gpu = app.Pc.Gpus.FirstOrDefault(item => item.IsDiscrete) ?? (app.Pc.Gpus.Count > 0 ? app.Pc.Gpus[0] : null);
            var hardwareClass = Community.HardwareClass(app.Pc.Cpu?.Name, gpu?.Name);
            return summaries.Where(summary => string.Equals(summary.HardwareClass, hardwareClass,
                StringComparison.OrdinalIgnoreCase)).ToArray();
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or System.Text.Json.JsonException)
        {
            app.Log.Info($"Base anônima: resumo por classe não concluído ({error.Message}).");
            return [];
        }
    }

    private static HttpClient Client(HttpMessageHandler? transport)
    {
        var http = transport is null ? new HttpClient() : new HttpClient(transport, disposeHandler: false);
        http.Timeout = TimeSpan.FromSeconds(6);
        http.DefaultRequestHeaders.UserAgent.ParseAdd($"NOVAIS-boost/{Program.Version}");
        return http;
    }
}
