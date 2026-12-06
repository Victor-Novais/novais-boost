using System.Text;

namespace NovaisBoost.Core;

/// <summary>Validates a tester supplied PC label without consulting the machine or account name.</summary>
public static class PcNamePolicy
{
    public const string SuggestedName = "Meu PC";
    public const int MinimumLength = 3;
    public const int MaximumLength = 40;

    public static string Normalize(string? name) => name?.Trim() ?? string.Empty;

    public static bool IsValid(string? name)
    {
        if (string.IsNullOrEmpty(name))
            return false;

        var length = 0;
        foreach (var rune in name.EnumerateRunes())
        {
            length++;
            if (!Rune.IsLetterOrDigit(rune) && rune.Value is not (' ' or '-'))
                return false;
        }

        return length is >= MinimumLength and <= MaximumLength;
    }
}
