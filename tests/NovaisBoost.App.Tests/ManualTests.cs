using NovaisBoost.App;

namespace NovaisBoost.App.Tests;

public sealed class ManualTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    public static TheoryData<string> Manuals => new() { "MANUAL.md", "MANUAL.en.md" };

    [Theory]
    [MemberData(nameof(Manuals))]
    public void ManualDocumentsEveryCommandAndEveryMenuScreen(string file)
    {
        var text = File.ReadAllText(Path.Combine(Root(), "docs", file));
        string[] others = ["--assistente", "--beta-convite", "--guardian", "--tarefa", "--aplicar", "--reverter-tudo", "--desinstalar", "--voltar-versao", "--versao", "--ajuda", "--json", "--confirmar"];
        Assert.All(ReadOnlyCommand.Flags.Concat(others), flag => Assert.Contains(flag, text, StringComparison.Ordinal));
        Assert.Contains(@"%ProgramData%\NOVAIS boost\logs", text, StringComparison.Ordinal);
        for (var number = 1; number <= 11; number++)
            Assert.Contains($"| {number} |", text, StringComparison.Ordinal);
    }

    [Fact]
    public void TheTwoManualsHaveTheSameStructure()
    {
        static int[] Shape(string text) => [text.Split('\n').Count(line => line.StartsWith("## ", StringComparison.Ordinal)),
            text.Split('\n').Count(line => line.StartsWith("| `--", StringComparison.Ordinal))];
        Assert.Equal(Shape(File.ReadAllText(Path.Combine(Root(), "docs", "MANUAL.md"))), Shape(File.ReadAllText(Path.Combine(Root(), "docs", "MANUAL.en.md"))));
    }
}
