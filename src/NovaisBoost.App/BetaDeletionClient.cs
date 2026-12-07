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
            using var content = new StringContent(requestBody, Encoding.UTF8, new MediaTypeHeaderValue("application/json"));
            using var response = client.PostAsync(beta.Endpoint, content).GetAwaiter().GetResult();
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException(Strings.T("beta.deletionFailed"));

            app.Log.Info(Strings.T("beta.deletionRequested"));
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("beta.deletionSent"))}[/]");
            return true;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or InvalidOperationException or ArgumentException)
        {
            app.Log.Warning($"{Strings.T("beta.deletionFailed")} ({error.GetType().Name})");
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("beta.deletionFailed"))}[/]");
            return false;
        }
    }

    private static bool AskDeletion(string question) => AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title(Markup.Escape(question))
        .AddChoices(Strings.T("beta.deletion.send"), Strings.T("beta.deletion.decline"))) == Strings.T("beta.deletion.send");
}
