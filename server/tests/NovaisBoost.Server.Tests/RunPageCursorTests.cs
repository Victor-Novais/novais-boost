using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Tests;

public sealed class RunPageCursorTests
{
    [Fact]
    public void EncodedCursorRoundTripsUtcTimestampAndIdentifier()
    {
        var expected = new RunPageCursor(
            new DateTimeOffset(2026, 12, 16, 12, 34, 56, TimeSpan.FromHours(-3)),
            Guid.Parse("8a9ec654-1947-477e-a72c-812b7506d26a"));

        Assert.True(RunPageCursor.TryDecode(expected.Encode(), out var actual));
        Assert.Equal(expected.StartedAt.ToUniversalTime(), actual.StartedAt);
        Assert.Equal(expected.Id, actual.Id);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not-a-cursor")]
    [InlineData("eHwx")]
    public void RejectsInvalidCursor(string value) => Assert.False(RunPageCursor.TryDecode(value, out _));
}
