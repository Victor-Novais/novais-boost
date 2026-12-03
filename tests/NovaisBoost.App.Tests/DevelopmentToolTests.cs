using System.Diagnostics;
using NovaisBoost.Core;

namespace NovaisBoost.App.Tests;

public sealed class DevelopmentToolTests
{
    [Fact]
    public async Task DevBuildFindsPresentMonWhenCached()
    {
        var root = AppContext.BaseDirectory;
        while (!File.Exists(Path.Combine(root, "NovaisBoost.slnx")))
            root = Path.GetDirectoryName(root) ?? throw new DirectoryNotFoundException();
        var temp = Directory.CreateTempSubdirectory("NovaisBoost-PresentMon-");
        try
        {
            var cached = Path.Combine(temp.FullName, PresentMonTool.FileName);
            File.WriteAllText(cached, "test fixture");
            var bin = Path.Combine(temp.FullName, "bin") + Path.DirectorySeparatorChar;
            var start = new ProcessStartInfo("dotnet") { WorkingDirectory = root, RedirectStandardOutput = true, RedirectStandardError = true };
            foreach (var argument in new[] { "msbuild", "src/NovaisBoost.App/NovaisBoost.App.csproj", "-t:CopyCachedPresentMon",
                         "-p:PresentMonCacheDirectory=" + temp.FullName, "-p:TargetDir=" + bin })
                start.ArgumentList.Add(argument);
            using var process = Process.Start(start) ?? throw new InvalidOperationException();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(30));
            var output = process.StandardOutput.ReadToEndAsync(timeout.Token);
            var errors = process.StandardError.ReadToEndAsync(timeout.Token);
            await process.WaitForExitAsync(timeout.Token);
            Assert.True(process.ExitCode == 0, await output + await errors);
            Assert.Equal("test fixture", File.ReadAllText(Path.Combine(bin, "tools", PresentMonTool.FileName)));
        }
        finally { temp.Delete(recursive: true); }
    }

}
