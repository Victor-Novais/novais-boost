using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class BetaDeletionClient
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static bool RequestDeletion(AppServices app, Func<string, bool>? confirm = null, HttpMessageHandler? transport = null)
    {
        var beta = app.Settings.BetaOrDefault;
        if (!BetaInvitation.IsValidEndpoint(beta.Endpoint) || !BetaInvitation.IsValidCode(beta.Code) ||
            !Guid.TryParseExact(beta.InstallationId, "D", out var installationId) || installationId == Guid.Empty)
        {
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(Strings.T("beta.deletionUnavailable"))}[/]");
            return false;
        }

        var question = Strings.T("beta.deletion.confirm", beta.Endpoint, beta.InstallationId);
        if (confirm is null && Console.IsInputRedirected || !(confirm?.Invoke(question) ?? AskDeletion(question)))
            return false;
        app.Log.Info(Strings.T("beta.deletionConfirmed"));

        try
        {
            var requestBody = JsonSerializer.Serialize(new
            {
                action = "delete",
                installationId = installationId.ToString("D"),
                code = beta.Code
            }, Json);
            // The invitation code stays bound to the receiver shown for this request.
            using var client = transport is null
                ? new HttpClient(new HttpClientHandler { AllowAutoRedirect = false })
                : new HttpClient(transport, disposeHandler: false);
            client.Timeout = TimeSpan.FromSeconds(6);
            using var request = new HttpRequestMessage(HttpMethod.Post, beta.Endpoint)
            {
                Content = new StringContent(requestBody, Encoding.UTF8, new MediaTypeHeaderValue("application/json"))
            };
            using var response = BetaReportHttp.SendWithAppsScriptRedirect(client, request,
                new Uri(beta.Endpoint!, UriKind.Absolute));
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(Strings.T("beta.deletionFailed"));

            var responseText = response.Content.ReadAsStringAsync().GetAwaiter().GetResult();
            var receiverResponse = JsonSerializer.Deserialize<DeletionResponse>(responseText, Json);
            if (receiverResponse?.Ok != true || receiverResponse.Deleted != true)
            {
                app.Log.Warning(Strings.T("beta.deletionFailed"));
                AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("beta.deletionFailed"))}[/]");
                return false;
            }

            app.Log.Info(Strings.T("beta.deletionRequested"));
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("beta.deletionSent"))}[/]");
            return true;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or JsonException or
                                      InvalidOperationException or ArgumentException or UriFormatException)
        {
            app.Log.Warning($"{Strings.T("beta.deletionFailed")} ({error.GetType().Name})");
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("beta.deletionFailed"))}[/]");
            return false;
        }
    }

    private static bool AskDeletion(string question) => AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title(Markup.Escape(question))
        .AddChoices(Strings.T("beta.deletion.send"), Strings.T("beta.deletion.decline"))) == Strings.T("beta.deletion.send");

    private sealed record DeletionResponse(bool Ok, bool Deleted);
}
