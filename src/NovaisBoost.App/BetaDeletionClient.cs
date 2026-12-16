using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class BetaDeletionClient
{
    internal static bool RequestDeletion(AppServices app, Func<string, bool>? confirm = null,
        HttpMessageHandler? transport = null, BetaInstallationTokenStore? tokenStore = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var beta = app.Settings.BetaOrDefault;
        if (!BetaInvitation.IsValidEndpoint(beta.Endpoint) || BetaInvitation.IsLegacyAppsScriptEndpoint(beta.Endpoint) ||
            !BetaInvitation.IsValidCode(beta.Code) ||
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
            ReportServerClient.DeleteInstallation(beta, tokenStore ?? new BetaInstallationTokenStore(BetaInstallationTokenStore.DefaultPath), transport);
            app.Log.Info(Strings.T("beta.deletionRequested"));
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("beta.deletionSent"))}[/]");
            return true;
        }
        catch (Exception error) when (error is HttpRequestException or TaskCanceledException or InvalidOperationException or
                                      ArgumentException or UriFormatException or System.Security.Cryptography.CryptographicException or IOException)
        {
            var message = Strings.T(error is HttpRequestException && error.Message.Contains(Strings.T("beta.server.offline"), StringComparison.Ordinal)
                ? "beta.server.offline" : "beta.deletionFailed");
            app.Log.Info(message);
            AnsiConsole.MarkupLine($"[yellow]{Markup.Escape(message)}[/]");
            return false;
        }
    }

    private static bool AskDeletion(string question) => AnsiConsole.Prompt(new SelectionPrompt<string>()
        .Title(Markup.Escape(question))
        .AddChoices(Strings.T("beta.deletion.send"), Strings.T("beta.deletion.decline"))) == Strings.T("beta.deletion.send");
}
