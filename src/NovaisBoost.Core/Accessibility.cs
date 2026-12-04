namespace NovaisBoost.Core;

/// <summary>
/// F39.4: no state is carried by color alone. Every green/yellow/red in the terminal comes with a word (and a glyph) from here, so the
/// screen reads the same with NO_COLOR, on a monochrome terminal, for color-blind users and through a screen reader.
/// </summary>
public static class Accessibility
{
    /// <summary>"OK", "ATENÇÃO", "CRÍTICO" or "INFO" in the language in use; null severity means healthy.</summary>
    public static string Label(Severity? severity) => Strings.T(severity switch
    {
        null => "a11y.ok",
        Severity.Critical => "a11y.critical",
        Severity.Warning => "a11y.warning",
        _ => "a11y.info"
    });

    /// <summary>Glyph plus word, e.g. "✗ CRÍTICO"; the glyph differs per state so the shape alone is enough.</summary>
    public static string Mark(Severity? severity) => severity switch
    {
        null => "✓ ",
        Severity.Critical => "✗ ",
        Severity.Warning => "▲ ",
        _ => "● "
    } + Label(severity);

    /// <summary>Health score bands used by the diagnostic bar: 80+ good, 60-79 attention, below 60 critical.</summary>
    public static Severity? ScoreBand(int score) => score >= 80 ? null : score >= 60 ? Severity.Warning : Severity.Critical;

    /// <summary>"▲ melhor" or "▼ pior" for a before × after change, next to the signed percentage.</summary>
    public static string Direction(bool better) => (better ? "▲ " : "▼ ") + Strings.T(better ? "a11y.better" : "a11y.worse");
}
