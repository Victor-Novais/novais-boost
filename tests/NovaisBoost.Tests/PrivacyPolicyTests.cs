namespace NovaisBoost.Tests;

public sealed class PrivacyPolicyTests
{
    [Fact]
    public void BetaSectionContainsRequiredPrivacyDisclosureKeywords()
    {
        var policy = File.ReadAllText(Path.Combine(RepositoryRoot(), "docs", "PRIVACIDADE.md"));
        const string heading = "## Programa beta";
        var start = policy.IndexOf(heading, StringComparison.Ordinal);
        Assert.True(start >= 0, "A política precisa de uma seção explícita Programa beta.");

        var section = policy[start..];
        var nextHeading = section.IndexOf("\n## ", heading.Length, StringComparison.Ordinal);
        if (nextHeading >= 0)
            section = section[..nextHeading];

        foreach (var keyword in new[]
        {
            "consentimento", "pseudonimizados", "MachineName", "HTTPS", "ID aleatório", "fila",
            "30 dias", "exclusão", "PostgreSQL", "DPAPI", "token"
        })
            Assert.Contains(keyword, section, StringComparison.OrdinalIgnoreCase);
    }

    private static string RepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("Raiz do repositório não encontrada.");
    }
}
