using System.Globalization;
using System.Runtime.CompilerServices;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

internal static class TestCultureBootstrap
{
    [ModuleInitializer]
    internal static void Initialize()
    {
        var reference = CultureInfo.GetCultureInfo(Strings.Portuguese);
        CultureInfo.DefaultThreadCurrentCulture = reference;
        CultureInfo.DefaultThreadCurrentUICulture = reference;
        Strings.Use(Strings.Portuguese);
    }
}
