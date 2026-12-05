using NovaisBoost.Core;

namespace NovaisBoost.Tests;

public sealed class GameCrashMatcherTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public void MatchesByFullPathAndIgnoresEventsOutsideTheWindow()
    {
        var game = new GameInstall("Game", @"C:\Games\game.exe", DiskMedia.Ssd);
        var events = new[]
        {
            new GameCrashEvent(Now.AddDays(-2), @"C:\Games\game.exe", "game.exe", 1000),
            new GameCrashEvent(Now.AddDays(-31), @"C:\Games\game.exe", "game.exe", 1000),
            new GameCrashEvent(Now.AddDays(-1), @"C:\Other\game.exe", "game.exe", 1002)
        };

        var summary = Assert.Single(GameCrashMatcher.Summarize([game], events, Now, 30));

        Assert.Equal(1, summary.Count);
        Assert.Equal(Now.AddDays(-2), summary.Latest);
    }

    [Fact]
    public void BasenameFallbackRequiresAUniqueInstalledExecutable()
    {
        var first = new GameInstall("First", @"C:\Games\game.exe", DiskMedia.Ssd);
        var second = new GameInstall("Second", @"D:\Games\game.exe", DiskMedia.Ssd);
        var crash = new GameCrashEvent(Now.AddHours(-1), null, "game.exe", 1002);

        Assert.Empty(GameCrashMatcher.Summarize([first, second], [crash], Now, 30));
        Assert.Equal("First", Assert.Single(GameCrashMatcher.Summarize([first], [crash], Now, 30)).GameName);
    }
}
