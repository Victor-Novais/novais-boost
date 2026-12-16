using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

/// <summary>--beta-status: shows, without any network call, whether this PC can send run reports and what is missing.</summary>
internal static class BetaStatusCommand
{
    internal static int Run(AppServices app, bool testServer = false, HttpMessageHandler? transport = null)
    {
        ArgumentNullException.ThrowIfNull(app);
        var beta = app.Settings.BetaOrDefault;
        var state = BetaReadiness.Check(app.Settings);
        var table = new Table().Border(TableBorder.Rounded).BorderColor(new Color(168, 85, 247))
            .AddColumn(Strings.T("beta.status.item")).AddColumn(Strings.T("beta.status.value"));
        table.AddRow(Markup.Escape(Strings.T("beta.status.receiver")), Markup.Escape(Host(beta.Endpoint)));
        table.AddRow(Markup.Escape(Strings.T("beta.status.code")),
            Markup.Escape(Strings.T(BetaInvitation.IsValidCode(beta.Code) ? "beta.status.present" : "beta.status.absent")));
        table.AddRow(Markup.Escape(Strings.T("beta.status.consent")), Markup.Escape(Strings.T(
            !beta.Prompted ? "beta.status.consentNotAsked" : beta.Enabled ? "beta.status.consentGiven" : "beta.status.consentDeclined")));
        table.AddRow(Markup.Escape(Strings.T("beta.status.pcName")), Markup.Escape(beta.PcName ?? Strings.T("beta.status.absent")));
        table.AddRow(Markup.Escape(Strings.T("beta.status.installation")),
            Markup.Escape(beta.InstallationId is { Length: >= 6 } id ? id[..6] : Strings.T("beta.status.absent")));
        table.AddRow(Markup.Escape(Strings.T("beta.status.pending")), BetaReportQueue.PendingCount(app).ToString(System.Globalization.CultureInfo.InvariantCulture));
        var serverAvailable = !testServer || ReportServerClient.TestHealth(beta.Endpoint, transport);
        if (testServer)
            table.AddRow(Markup.Escape(Strings.T("beta.status.server")),
                Markup.Escape(Strings.T(serverAvailable ? "beta.status.server.online" : "beta.status.server.offline")));
        AnsiConsole.Write(table);
        var color = state == BetaReadinessState.Ready ? "green" : "yellow";
        AnsiConsole.MarkupLine($"[{color}]{Markup.Escape(Strings.T(BetaReadiness.TextKey(state)))}[/]");
        app.Log.Info($"Beta status: {state}.");
        return state == BetaReadinessState.Ready && serverAvailable ? 0 : 1;
    }

    // Only the host is shown: the full /exec URL is private to the developer and the testers who received it.
    private static string Host(string? endpoint) =>
        Uri.TryCreate(endpoint, UriKind.Absolute, out var uri) ? uri.Host : Strings.T("beta.status.absent");
}
