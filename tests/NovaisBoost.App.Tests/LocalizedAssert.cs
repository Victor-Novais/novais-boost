namespace NovaisBoost.App.Tests;

internal static class LocalizedAssert
{
    public static void Contains(string portuguese, string english, string actual) =>
        Assert.True(actual.Contains(portuguese, StringComparison.Ordinal) || actual.Contains(english, StringComparison.Ordinal),
            $"Expected Portuguese or English text. Actual: {actual}");

    public static void Equal(string portuguese, string english, string actual) =>
        Assert.True(actual == portuguese || actual == english, $"Expected Portuguese or English text. Actual: {actual}");
}
