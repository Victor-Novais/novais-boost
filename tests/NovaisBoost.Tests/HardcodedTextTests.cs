using System.Text.Json;
using System.Text.RegularExpressions;

namespace NovaisBoost.Tests;

/// <summary>
/// F32.5: visible Portuguese text belongs in data/i18n, not in the code. This test counts the literals that still look like visible
/// Portuguese in each source file and compares with a baseline: a file may never get worse, and when it gets better the baseline has to
/// go down with it, so the count only moves toward zero. NOVAIS_UPDATE_BASELINE=1 rewrites the baseline.
/// </summary>
public sealed partial class HardcodedTextTests
{
    private static string Root()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "AGENTS.md")))
            directory = directory.Parent;
        return directory?.FullName ?? throw new DirectoryNotFoundException("repository root");
    }

    private static readonly JsonSerializerOptions Indented = new() { WriteIndented = true };

    [GeneratedRegex("\"((?:[^\"\\\\\\n]|\\\\.)*)\"")]
    private static partial Regex Literal();

    [GeneratedRegex(@"[áàâãéêíóôõúçÁÀÂÃÉÊÍÓÔÕÚÇ]|\b(de|do|da|para|com|que|não|seu|sua|uma|um|ajuste|ajustes|aplicar|nenhum|erro|use|veja|tela|jogo|jogos|em|na|nas|nos|por|mais|menos|sem|ativo|ativa|ativado|ativada|desativado|desativada|habilitado|desabilitado|todas|todos|novo|nova|atual|anterior|depois|antes|quando|durante|agora|arquivo|caminho|clique|selecione|digite|inicie|feche|abrir|fechar|pasta|baixo|alto|carregando|conectado|desconectado|requer|precisa|suporta|capturado|capturada|iniciado|iniciada|parado|interrompido|abre|aberto|pede|administrador|voltar|reverter|confirmar|cancelar|continuar|descartar|opção|opções|opcao|opcoes|nenhuma|atualizar|segurança|dispositivo|processador|memória|energia|temperatura|conhecido|desconhecido|possível|executar|executado|instalado|instalada|recomendado|recomendada|incompatível|detectado|detectada|encontrado|encontrada|concluído|concluída|pendente|falha|falhou|sucesso|problema|problemas|resolvido|resolvida|apague|limpe|abra|reabra|obrigatório|obrigatória|ajuda|reparo|reparar|relatório|configuração|configurações)\b", RegexOptions.IgnoreCase)]
    private static partial Regex Portuguese();

    [GeneratedRegex(@"\b(log|Log)\.(Info|Warning|Error)\(")]
    private static partial Regex LogCall();

    internal static int Count(string source)
    {
        var count = 0;
        foreach (var raw in source.Split('\n'))
        {
            var line = raw.Trim();
            if (line.StartsWith("//", StringComparison.Ordinal) || LogCall().IsMatch(line))
                continue;
            foreach (Match match in Literal().Matches(raw))
            {
                var text = match.Groups[1].Value;
                if (text.Length >= 6 && text.Contains(' ', StringComparison.Ordinal) && !IsInvariant(text) && Portuguese().IsMatch(text))
                    count++;
            }
        }
        return count;
    }

    private static bool IsInvariant(string text) => text.StartsWith("--", StringComparison.Ordinal) ||
        text is "NOVAIS boost.anterior.exe" or "NOVAIS boost.novo.exe" or "PresentMon MsUntilDisplayed / DisplayedTime = NA";

    private static SortedDictionary<string, int> Scan(string root)
    {
        var counts = new SortedDictionary<string, int>(StringComparer.Ordinal);
        foreach (var file in Directory.EnumerateFiles(Path.Combine(root, "src"), "*.cs", SearchOption.AllDirectories))
        {
            var relative = Path.GetRelativePath(root, file).Replace('\\', '/');
            if (relative.Contains("/obj/", StringComparison.Ordinal) || relative.Contains("/bin/", StringComparison.Ordinal))
                continue;
            if (Count(File.ReadAllText(file)) is var count and > 0)
                counts[relative] = count;
        }
        return counts;
    }

    [Fact]
    public void ScannerCountsVisiblePortugueseLiteralsAndIgnoresKeysLogsAndComments()
    {
        Assert.Equal(1, Count("AnsiConsole.MarkupLine(\"Você não tem ajustes aplicados.\");"));
        Assert.Equal(0, Count("AnsiConsole.MarkupLine(Strings.T(\"menu.invalid\"));"));
        Assert.Equal(0, Count("log.Info(\"Atualização não instalada para o usuário.\");"));
        Assert.Equal(0, Count("// Aplicar todos os ajustes de uma vez"));
        Assert.Equal(0, Count("var name = \"native\";"));
        Assert.Equal(2, Count("Row(\"Nenhum ajuste aplicado\", \"Use o menu de jogos\");"));
        Assert.Equal(1, Count("AnsiConsole.MarkupLine(\"Abre o menu (pede administrador).\");"));
        Assert.Equal(1, Count("AnsiConsole.MarkupLine(\"Monitor em segundo plano.\");"));
        Assert.Equal(1, Count("AnsiConsole.MarkupLine(Item(4, \"Ajustes individuais\"));"));
    }

    [Fact]
    public void VisibleTextOnlyMovesTowardTheLanguageFiles()
    {
        var root = Root();
        var path = Path.Combine(root, "tests", "NovaisBoost.Tests", "hardcoded-text-baseline.json");
        var current = Scan(root);
        if (Environment.GetEnvironmentVariable("NOVAIS_UPDATE_BASELINE") == "1")
        {
            File.WriteAllText(path, JsonSerializer.Serialize(current, Indented) + "\n");
            return;
        }
        Assert.Empty(current);
        var baseline = JsonSerializer.Deserialize<Dictionary<string, int>>(File.ReadAllText(path))!;
        var worse = current.Where(pair => pair.Value > baseline.GetValueOrDefault(pair.Key)).Select(pair => $"{pair.Key}: {baseline.GetValueOrDefault(pair.Key)} → {pair.Value}").ToArray();
        Assert.True(worse.Length == 0, "New visible Portuguese text in code. Put it in data/i18n and use Strings.T:\n" + string.Join("\n", worse));
        var better = baseline.Where(pair => current.GetValueOrDefault(pair.Key) < pair.Value).Select(pair => $"{pair.Key}: {pair.Value} → {current.GetValueOrDefault(pair.Key)}").ToArray();
        Assert.True(better.Length == 0, "Text was moved to data/i18n: lower the baseline (NOVAIS_UPDATE_BASELINE=1 dotnet test --filter HardcodedTextTests).\n" + string.Join("\n", better));
    }
}
