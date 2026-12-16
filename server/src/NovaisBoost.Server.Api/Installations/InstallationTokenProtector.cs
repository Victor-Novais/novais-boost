using System.Security.Cryptography;
using System.Text;

namespace NovaisBoost.Server.Api.Installations;

public interface IInstallationTokenProtector
{
    bool TryIssue(out IssuedInstallationToken token);

    bool TryHash(string token, out string tokenHash);
}

public sealed record IssuedInstallationToken(string Value, string Hash);

public sealed class InstallationTokenProtector : IInstallationTokenProtector
{
    private const int TokenByteLength = 32;
    private readonly byte[] _pepper;

    public InstallationTokenProtector(string? pepper)
    {
        _pepper = string.IsNullOrEmpty(pepper) ? [] : Encoding.UTF8.GetBytes(pepper);
    }

    public bool TryIssue(out IssuedInstallationToken token)
    {
        if (_pepper.Length < TokenByteLength)
        {
            token = new IssuedInstallationToken(string.Empty, string.Empty);
            return false;
        }

        var tokenBytes = RandomNumberGenerator.GetBytes(TokenByteLength);
        var value = EncodeBase64Url(tokenBytes);
        var hash = ComputeHash(tokenBytes);
        token = new IssuedInstallationToken(value, hash);
        CryptographicOperations.ZeroMemory(tokenBytes);
        return true;
    }

    public bool TryHash(string token, out string tokenHash)
    {
        tokenHash = string.Empty;
        if (_pepper.Length < TokenByteLength || !TryDecodeBase64Url(token, out var tokenBytes))
        {
            return false;
        }

        if (tokenBytes.Length != TokenByteLength)
        {
            CryptographicOperations.ZeroMemory(tokenBytes);
            return false;
        }

        tokenHash = ComputeHash(tokenBytes);
        CryptographicOperations.ZeroMemory(tokenBytes);
        return true;
    }

    private string ComputeHash(ReadOnlySpan<byte> tokenBytes) =>
        Convert.ToHexStringLower(HMACSHA256.HashData(_pepper, tokenBytes));

    private static string EncodeBase64Url(ReadOnlySpan<byte> bytes) =>
        Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static bool TryDecodeBase64Url(string value, out byte[] bytes)
    {
        bytes = [];
        if (value.Length != 43 || value.Any(character =>
                !(char.IsAsciiLetterOrDigit(character) || character is '-' or '_')))
        {
            return false;
        }

        try
        {
            bytes = Convert.FromBase64String(value.Replace('-', '+').Replace('_', '/') + "=");
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
