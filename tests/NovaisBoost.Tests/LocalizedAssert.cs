namespace NovaisBoost.Tests;

internal static class LocalizedAssert
{
    public static void Equal(string portuguese, string english, string actual) =>
        Assert.True(actual == portuguese || actual == english,
            $"Expected the Portuguese or English text. Actual: {actual}");

    public static void Contains(string portuguese, string english, string actual) =>
        Assert.True(actual.Contains(portuguese, StringComparison.Ordinal) || actual.Contains(english, StringComparison.Ordinal),
            $"Expected either Portuguese text '{portuguese}' or English text '{english}'. Actual: {actual}");
}
