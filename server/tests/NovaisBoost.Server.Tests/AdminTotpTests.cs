using System.Text;
using NovaisBoost.Server.Api.Security;

namespace NovaisBoost.Server.Tests;

public sealed class AdminTotpTests
{
    [Fact]
    public void GenerateMatchesRfc6238Sha1Vector()
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");

        Assert.Equal("287082", AdminTotp.Generate(secret, 1));
    }

    [Fact]
    public void VerificationAllowsOneStepDriftAndRejectsReuse()
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");
        var now = DateTimeOffset.FromUnixTimeSeconds(90);
        var previousStepCode = AdminTotp.Generate(secret, 2);

        Assert.True(AdminTotp.TryGetAcceptedStep(secret, previousStepCode, now, null, out var acceptedStep));
        Assert.Equal(2, acceptedStep);
        Assert.False(AdminTotp.TryGetAcceptedStep(secret, previousStepCode, now, acceptedStep, out _));
        Assert.False(AdminTotp.TryGetAcceptedStep(secret, "000000", now, null, out _));
    }

    [Theory]
    [InlineData("12345")]
    [InlineData("12a456")]
    [InlineData("1234567")]
    public void VerificationRejectsMalformedCode(string code)
    {
        var secret = Encoding.ASCII.GetBytes("12345678901234567890");

        Assert.False(AdminTotp.TryGetAcceptedStep(secret, code, DateTimeOffset.FromUnixTimeSeconds(90), null, out _));
    }

    [Fact]
    public void CsrfTokenIsBoundToTheOpaqueSessionToken()
    {
        var token = AdminSessionSecurity.NewOpaqueToken();
        var csrfToken = AdminSessionSecurity.CreateCsrfToken(token);

        Assert.Matches("^[A-Za-z0-9_-]{43}$", token);
        Assert.True(AdminSessionSecurity.IsValidCsrfToken(token, csrfToken));
        Assert.False(AdminSessionSecurity.IsValidCsrfToken("another-session-token", csrfToken));
        Assert.False(AdminSessionSecurity.IsValidCsrfToken(token, "invalid token"));
        Assert.Equal(AdminSessionSecurity.HashToken(token), AdminSessionSecurity.HashToken(token));
        Assert.NotEqual(AdminSessionSecurity.HashToken(token), AdminSessionSecurity.HashToken(csrfToken));
    }
}
