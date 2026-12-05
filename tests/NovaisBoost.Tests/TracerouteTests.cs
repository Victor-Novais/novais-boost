using NovaisBoost.Core;

namespace NovaisBoost.Tests;

[Collection(LanguageSensitiveTests.Name)]
public sealed class TracerouteTests
{
    private static TracerouteHop Hop(int ttl, string? address, double loss, double ms) =>
        new(ttl, address, 10, (int)Math.Round(10 * (100 - loss) / 100), ms, ms * 1.2);

    private static TracerouteReport Route(bool reached, params TracerouteHop[] hops) => new("servidor.exemplo", hops, reached);

    [Theory]
    [InlineData("192.168.0.1", true)]
    [InlineData("10.20.30.40", true)]
    [InlineData("172.16.5.1", true)]
    [InlineData("172.31.255.255", true)]
    [InlineData("172.32.0.1", false)]
    [InlineData("169.254.10.1", true)]
    [InlineData("100.64.0.1", false)]
    [InlineData("177.10.20.30", false)]
    [InlineData("fe80::1", true)]
    [InlineData("fd12:3456::1", true)]
    [InlineData("2001:db8::1", false)]
    [InlineData("não é endereço", false)]
    public void PrivateAddressesAreTheHomeNetwork(string address, bool expected) => Assert.Equal(expected, TracerouteAnalysis.IsPrivate(address));

    [Fact]
    public void SegmentsFollowTheAddressAndTheDestination()
    {
        var report = Route(true, Hop(1, "192.168.0.1", 0, 1), Hop(2, "100.64.1.1", 0, 8), Hop(3, "177.1.1.1", 0, 12), Hop(4, "52.1.1.1", 0, 20));
        Assert.Equal([NetworkSegment.Home, NetworkSegment.Provider, NetworkSegment.Provider, NetworkSegment.Server],
            Enumerable.Range(0, 4).Select(index => TracerouteAnalysis.SegmentOf(report, index)));
        Assert.Equal(NetworkSegment.Provider, TracerouteAnalysis.SegmentOf(Route(false, Hop(1, "52.1.1.1", 0, 5)), 0));
        // The provider numbers its own routers privately: a private address after the second hop is not the home network.
        Assert.Equal(NetworkSegment.Provider, TracerouteAnalysis.SegmentOf(Hop(4, "172.27.1.5", 0, 2), isDestination: false));
        Assert.Equal(NetworkSegment.Home, TracerouteAnalysis.SegmentOf(Hop(2, "192.168.1.1", 0, 2), isDestination: false));
    }

    [Fact]
    public void LossThatStartsAtHomeAndNeverStopsIsAHomeProblem()
    {
        var report = Route(true, Hop(1, "192.168.0.1", 30, 2), Hop(2, "177.1.1.1", 25, 10), Hop(3, "52.1.1.1", 20, 25));
        Assert.Equal(0, TracerouteAnalysis.PersistentLossHop(report));
        Assert.Equal("route-loss-home", Assert.Single(TracerouteAnalysis.Evaluate(report), finding => finding.Severity == Severity.Warning).Id);
    }

    [Fact]
    public void LossAtOneRouterThatLaterHopsDoNotShowIsOnlyIcmpRateLimiting()
    {
        var report = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "177.1.1.1", 60, 10), Hop(3, "177.2.2.2", 0, 12), Hop(4, "52.1.1.1", 0, 25));
        Assert.Null(TracerouteAnalysis.PersistentLossHop(report));
        Assert.Empty(TracerouteAnalysis.Evaluate(report));
    }

    [Fact]
    public void LossFromTheProviderOnwardIsAProviderProblem()
    {
        var report = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "177.1.1.1", 0, 8), Hop(3, "177.2.2.2", 15, 12), Hop(4, "52.1.1.1", 20, 30));
        var finding = Assert.Single(TracerouteAnalysis.Evaluate(report));
        Assert.Equal("route-loss-provider", finding.Id);
        Assert.Contains("177.2.2.2", finding.Title);
    }

    [Fact]
    public void LossOnlyAtTheDestinationIsAServerProblem()
    {
        var report = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "177.1.1.1", 0, 8), Hop(3, "52.1.1.1", 40, 30));
        Assert.Equal("route-loss-server", Assert.Single(TracerouteAnalysis.Evaluate(report)).Id);
    }

    [Fact]
    public void SilentHopsDoNotCountAsPersistentLossButAnUnreachedTargetIsExplained()
    {
        var report = Route(false, Hop(1, "192.168.0.1", 0, 2), Hop(2, null, 100, 0), Hop(3, "177.1.1.1", 0, 9));
        Assert.Null(TracerouteAnalysis.PersistentLossHop(report));
        Assert.Equal(["route-not-reached"], TracerouteAnalysis.Evaluate(report).Select(finding => finding.Id));
        Assert.Empty(TracerouteAnalysis.Evaluate(Route(true)));
    }

    [Fact]
    public void ALatencyJumpThatLastsIsLocatedButOnePassingSpikeIsNot()
    {
        var jump = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "177.1.1.1", 0, 10), Hop(3, "177.2.2.2", 0, 90), Hop(4, "52.1.1.1", 0, 95));
        Assert.Equal(2, TracerouteAnalysis.LatencyJumpHop(jump));
        Assert.Equal("route-latency-provider", Assert.Single(TracerouteAnalysis.Evaluate(jump)).Id);

        var spike = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "177.1.1.1", 0, 120), Hop(3, "177.2.2.2", 0, 12), Hop(4, "52.1.1.1", 0, 25));
        Assert.Null(TracerouteAnalysis.LatencyJumpHop(spike));
    }

    [Fact]
    public void SummaryReportsHopsDestinationAndLoss()
    {
        var clean = Route(true, Hop(1, "192.168.0.1", 0, 2), Hop(2, "52.1.1.1", 0, 28));
        Assert.Equal([Strings.T("route.hops", 2), Strings.T("route.destination", 28d), Strings.T("route.noLoss", 0d)], Summary(clean));
        var lossy = Route(true, Hop(1, "192.168.0.1", 20, 2), Hop(2, "52.1.1.1", 30, 28));
        Assert.EndsWith(Strings.T("route.persistentLoss", 1), TracerouteAnalysis.Summary(lossy), StringComparison.Ordinal);
        Assert.Equal([Strings.T("route.hops", 1)], Summary(Route(false, Hop(1, "192.168.0.1", 0, 2)))[..1]);
    }

    private static string[] Summary(TracerouteReport report) => TracerouteAnalysis.Summary(report).Split(" · ");

    [Fact]
    public void HopsDescribeTheirSegmentLatencyAndLoss()
    {
        var hop = Hop(3, "177.1.1.1", 10, 12.34);
        var latency = 12.34.ToString("0.0", System.Globalization.CultureInfo.GetCultureInfo(Strings.Language));
        Assert.Equal($"3 · 177.1.1.1 · {Strings.T("route.segment.provider")} · {latency} ms · 10%", TracerouteAnalysis.Describe(hop, NetworkSegment.Provider));
        Assert.Equal($"4 · * · {Strings.T("route.segment.server")} · — · 100%", TracerouteAnalysis.Describe(Hop(4, null, 100, 0), NetworkSegment.Server));
    }
}
