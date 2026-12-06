using System.Text;
using NovaisBoost.Core;
using Spectre.Console;

namespace NovaisBoost.App;

internal static class RunReportOpinion
{
    private const int MaxCommentCharacters = 500;

    public static bool HasAppliedAdjustment(RunReport report) => report.Identification.Mode == RunReportMode.Apply &&
        report.TweakResults.Any(result => result.Outcome.Status is TweakOutcomeStatus.AppliedVerified or TweakOutcomeStatus.AppliedUnverified);

    public static RunReportTesterOpinion Ask(TextReader? input = null, TextWriter? output = null)
    {
        input ??= Console.In;
        int? rating = null;
        while (true)
        {
            WriteLine(Strings.T("runReport.opinion.prompt"), output);
            var answer = input.ReadLine();
            if (string.IsNullOrWhiteSpace(answer))
                return new(null, null);
            if (int.TryParse(answer, out var parsed) && parsed is >= 1 and <= 5)
            {
                rating = parsed;
                break;
            }
            WriteLine(Strings.T("runReport.opinion.ratingInvalid"), output);
        }

        WriteLine(Strings.T("runReport.opinion.commentPrompt"), output);
        return Create(rating, input.ReadLine(), output);
    }

    public static RunReport Collect(RunReport report, TextReader? input = null, TextWriter? output = null) =>
        report with { TesterOpinion = Ask(input, output) };

    public static RunReportTesterOpinion Create(int? rating, string? comment, TextWriter? output = null)
    {
        if (rating is < 1 or > 5)
            throw new ArgumentOutOfRangeException(nameof(rating), "Rating must be from 1 to 5.");
        comment = comment?.Trim();
        if (string.IsNullOrEmpty(comment))
            return new(rating, null);

        var runes = comment.EnumerateRunes().ToArray();
        if (runes.Length > MaxCommentCharacters)
        {
            WriteLine(Strings.T("runReport.opinion.commentTruncated", MaxCommentCharacters), output);
            comment = string.Concat(runes.Take(MaxCommentCharacters).Select(rune => rune.ToString()));
        }
        return new(rating, comment);
    }

    private static void WriteLine(string text, TextWriter? output)
    {
        if (output is null)
            AnsiConsole.WriteLine(text);
        else
            output.WriteLine(text);
    }
}
