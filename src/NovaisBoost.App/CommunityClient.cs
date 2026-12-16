using System.Net.Http;
using System.Text;
using NovaisBoost.Core;

namespace NovaisBoost.App;

/// <summary>F21 client: POST /v1/results after an A/B test, GET /v1/evidence?cpu=&amp;gpu= for the review. Opt-in only.</summary>
internal static class CommunityClient
{
    /// <summary>
    /// Address of the deployed backend (backend/README.md). Null until the service exists: then nothing is ever sent and the
    /// consent screen is not shown. community.endpoint in settings.json overrides it.
    /// </summary>
    public const string? DefaultEndpoint = null;

    public static string? Configured(AppSettings settings)
    {
        var endpoint = settings.CommunityOrDefault.Endpoint ?? DefaultEndpoint;
        return BetaInvitation.IsLegacyAppsScriptEndpoint(endpoint) ? null : endpoint?.TrimEnd('/');
    }

    private static string? Endpoint(AppServices app) =>
        app.Settings is var settings && settings.CommunityOrDefault.Enabled ? Configured(settings) : null;

    public static void Send(AppServices app, IReadOnlyList<LocalEvidenceEntry> entries, HttpMessageHandler? transport = null)
    {
        if (Endpoint(app) is not { } endpoint || entries.Count == 0)
            return;
        try
        {
            var json = Community.ToJson(Community.Build(app.Pc, entries, Program.Version));
            using var http = Client(transport);
            using var response = http.PostAsync($"{endpoint}/v1/results", new StringContent(json, Encoding.UTF8, "application/json")).GetAwaiter().GetResult();
            app.Log.Info($"Base anônima: resultado enviado ({(int)response.StatusCode}).");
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
            var url = $"{endpoint}/v1/evidence?cpu={Uri.EscapeDataString(Community.Model(app.Pc.Cpu?.Name))}&gpu={Uri.EscapeDataString(Community.Model(gpu?.Name))}";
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
            var summaries = Community.ParseClassSummaries(http.GetStringAsync($"{endpoint}/v1/summary").GetAwaiter().GetResult());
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
