using System.Text;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class BetaInvitationCommand
{
    private const int MaximumInvitationBytes = 16 * 1024;

    internal static int? TryRun(string[] args, AppServices app)
    {
        var index = Array.FindIndex(args, argument => argument.Equals("--beta-convite", StringComparison.OrdinalIgnoreCase));
        if (index < 0)
            return null;
        if (index != 0 || args.Length != 2 || args[1].StartsWith("--", StringComparison.Ordinal))
        {
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("beta.inviteUsage"))}[/]");
            return 2;
        }

        try
        {
            ImportFile(args[1], app);
            AnsiConsole.MarkupLine($"[green]{Markup.Escape(Strings.T("beta.inviteImported"))}[/]");
            FirstRun.OfferBeta(app);
            return 0;
        }
        catch (Exception error) when (error is InvalidDataException or IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            app.Log.Warning($"{Strings.T("beta.inviteReadFailed")} ({error.GetType().Name})");
            AnsiConsole.MarkupLine($"[red]{Markup.Escape(Strings.T("beta.inviteReadFailed"))}[/]");
            return 2;
        }
    }

    internal static BetaInvitation ImportFile(string path, AppServices app)
    {
        if (!File.Exists(path))
            throw new InvalidDataException(Strings.T("beta.inviteMissing"));
        var file = new FileInfo(path);
        if (file.Length > MaximumInvitationBytes)
            throw new InvalidDataException(Strings.T("beta.inviteInvalid"));

        var invitation = BetaInvitation.Parse(File.ReadAllText(path, Encoding.UTF8));
        var settings = app.Settings;
        var beta = settings.BetaOrDefault with
        {
            Enabled = false,
            Prompted = false,
            Endpoint = invitation.Endpoint,
            Code = invitation.Code,
            ConsentEndpoint = null
        };
        var community = settings.CommunityOrDefault;
        var errors = settings.ErrorReportsOrDefault;
        (settings with
        {
            Beta = beta,
            Community = !string.Equals(community.Endpoint, invitation.Endpoint, StringComparison.Ordinal)
                ? community with { Endpoint = null, Enabled = false, Prompted = false }
                : settings.Community,
            ErrorReports = !string.Equals(errors.Endpoint, invitation.Endpoint, StringComparison.Ordinal)
                ? errors with { Endpoint = null, Enabled = false }
                : settings.ErrorReports
        }).Save(app.DataDirectory);
        app.Log.Info(Strings.T("beta.inviteImportedLog"));
        return invitation;
    }
}
