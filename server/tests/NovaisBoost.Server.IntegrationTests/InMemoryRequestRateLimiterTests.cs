using NovaisBoost.Server.Api.Security;

namespace NovaisBoost.Server.IntegrationTests;

public sealed class InMemoryRequestRateLimiterTests
{
    [Fact]
    public void FixedWindowRejectsAfterLimitAndResetsAtTheNextWindow()
    {
        var limiter = new InMemoryRequestRateLimiter();
        var start = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

        for (var count = 0; count < 10; count++)
        {
            Assert.True(limiter.TryAcquire("install-ip:203.0.113.9", 10, TimeSpan.FromHours(1), start).Allowed);
        }

        var rejected = limiter.TryAcquire("install-ip:203.0.113.9", 10, TimeSpan.FromHours(1), start);

        Assert.False(rejected.Allowed);
        Assert.True(rejected.RetryAfter > TimeSpan.Zero);
        Assert.True(limiter.TryAcquire(
            "install-ip:203.0.113.9",
            10,
            TimeSpan.FromHours(1),
            start.AddHours(1)).Allowed);
    }

    [Fact]
    public void InstallationAndIpPartitionsTrackTheirOwnSubmissionBudgets()
    {
        var limiter = new InMemoryRequestRateLimiter();
        var now = new DateTimeOffset(2026, 12, 16, 12, 0, 0, TimeSpan.Zero);

        for (var count = 0; count < 30; count++)
        {
            Assert.True(limiter.TryAcquire("send-install:1111", 30, TimeSpan.FromMinutes(1), now).Allowed);
        }

        Assert.False(limiter.TryAcquire("send-install:1111", 30, TimeSpan.FromMinutes(1), now).Allowed);
        Assert.True(limiter.TryAcquire("send-install:2222", 30, TimeSpan.FromMinutes(1), now).Allowed);

        for (var count = 0; count < 300; count++)
        {
            Assert.True(limiter.TryAcquire("send-ip:203.0.113.9", 300, TimeSpan.FromHours(1), now).Allowed);
        }

        Assert.False(limiter.TryAcquire("send-ip:203.0.113.9", 300, TimeSpan.FromHours(1), now).Allowed);
    }
}
