using System.Security.Cryptography;
using NovaisBoost.Core;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Tests;

public sealed class AdminSecurityTests
{
    [Fact]
    public async Task Argon2idHashVerifiesOnlyTheOriginalPassword()
    {
        const string password = "A-long-random-initial-password-42";
        var hash = await AdminPasswordHasher.HashAsync(password);

        Assert.StartsWith("$argon2id$v=19$m=65536,t=3,p=2$", hash, StringComparison.Ordinal);
        Assert.True(await AdminPasswordHasher.VerifyAsync(password, hash));
        Assert.False(await AdminPasswordHasher.VerifyAsync(password + "x", hash));
    }

    [Fact]
    public void TotpSeedIsEncryptedAndTamperProtected()
    {
        var key = RandomNumberGenerator.GetBytes(32);
        var secret = RandomNumberGenerator.GetBytes(20);
        var protectedSecret = TotpSecretProtector.Protect(secret, Convert.ToBase64String(key));

        Assert.DoesNotContain(Convert.ToBase64String(secret), protectedSecret, StringComparison.Ordinal);
        Assert.Equal(secret, TotpSecretProtector.Unprotect(protectedSecret, Convert.ToBase64String(key)));

        var parts = protectedSecret.Split('.');
        var ciphertext = Convert.FromBase64String(parts[2]);
        ciphertext[0] ^= 0x01;
        parts[2] = Convert.ToBase64String(ciphertext);
        Assert.ThrowsAny<CryptographicException>(() => TotpSecretProtector.Unprotect(string.Join('.', parts), Convert.ToBase64String(key)));
        CryptographicOperations.ZeroMemory(secret);
        CryptographicOperations.ZeroMemory(key);
        CryptographicOperations.ZeroMemory(ciphertext);
    }

    [Fact]
    public void DemoReportConformsToTheSharedContract()
    {
        var report = DemoReportFactory.Create(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Empty(RunReportValidator.Validate(report));
    }
}
