using System.Globalization;
using System.Runtime.CompilerServices;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

internal static class TestCultureBootstrap
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var language = Environment.GetEnvironmentVariable("NOVAIS_TEST_LANGUAGE");
        if (language is not (Strings.Portuguese or Strings.English))
            language = Strings.Portuguese;
        var reference = CultureInfo.GetCultureInfo(language);
        CultureInfo.DefaultThreadCurrentCulture = reference;
        CultureInfo.DefaultThreadCurrentUICulture = reference;
        Strings.Use(language);
    }
}
