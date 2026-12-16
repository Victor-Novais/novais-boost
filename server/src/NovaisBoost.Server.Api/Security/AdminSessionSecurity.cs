using System.Security.Cryptography;
using System.Text;

namespace NovaisBoost.Server.Api.Security;

public static class AdminSessionSecurity
{
    public const string CookieName = "novais-admin-session";
    public const string CsrfHeaderName = "X-CSRF-Token";
    private static readonly byte[] CsrfContext = "novais-admin-csrf-v1"u8.ToArray();

    public static string HashToken(string token)
    {
        var bytes = Encoding.UTF8.GetBytes(token);
        byte[]? hash = null;
        try
        {
            hash = SHA256.HashData(bytes);
            return Convert.ToHexStringLower(hash);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
            if (hash is not null)
            {
                CryptographicOperations.ZeroMemory(hash);
            }
        }
    }

    public static string CreateCsrfToken(string sessionToken)
    {
        var key = Encoding.UTF8.GetBytes(sessionToken);
        try
        {
            var token = HMACSHA256.HashData(key, CsrfContext);
            try
            {
                return Base64UrlEncode(token);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(token);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
        }
    }

    public static bool IsValidCsrfToken(string sessionToken, string? supplied)
    {
        if (string.IsNullOrEmpty(supplied) || supplied.Length != 43)
        {
            return false;
        }

        byte[] suppliedBytes;
        try
        {
            suppliedBytes = Base64UrlDecode(supplied);
        }
        catch (FormatException)
        {
            return false;
        }

        var expected = Base64UrlDecode(CreateCsrfToken(sessionToken));
        try
        {
            return suppliedBytes.Length == expected.Length && CryptographicOperations.FixedTimeEquals(suppliedBytes, expected);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(suppliedBytes);
            CryptographicOperations.ZeroMemory(expected);
        }
    }

    public static string NewOpaqueToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(32);
        try
        {
            return Base64UrlEncode(bytes);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }

    private static string Base64UrlEncode(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] Base64UrlDecode(string value)
    {
        if (value.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '-' or '_')))
        {
            throw new FormatException("Invalid base64url token.");
        }

        var base64 = value.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(base64 + new string('=', (4 - base64.Length % 4) % 4));
    }
}
