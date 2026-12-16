using System.Security.Cryptography;
using System.Text;
using Konscious.Security.Cryptography;

namespace NovaisBoost.Server.Data;

public static class AdminPasswordHasher
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int MemorySizeKiB = 65_536;
    private const int Iterations = 3;
    private const int DegreeOfParallelism = 2;

    public static async Task<string> HashAsync(string password)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(password);
        if (password.Length is < 16 or > 1_024)
        {
            throw new ArgumentOutOfRangeException(nameof(password), "Password length must be between 16 and 1024 characters.");
        }

        var salt = RandomNumberGenerator.GetBytes(SaltSize);
        var passwordBytes = Encoding.UTF8.GetBytes(password);
        try
        {
            var hash = await DeriveAsync(passwordBytes, salt);
            return $"$argon2id$v=19$m={MemorySizeKiB},t={Iterations},p={DegreeOfParallelism}${Encode(salt)}${Encode(hash)}";
        }
        finally
        {
            CryptographicOperations.ZeroMemory(salt);
            CryptographicOperations.ZeroMemory(passwordBytes);
        }
    }

    public static async Task<bool> VerifyAsync(string password, string encodedHash)
    {
        ArgumentNullException.ThrowIfNull(password);
        ArgumentException.ThrowIfNullOrWhiteSpace(encodedHash);
        var parts = encodedHash.Split('$', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 5 || parts[0] != "argon2id" || parts[1] != "v=19" ||
            parts[2] != $"m={MemorySizeKiB},t={Iterations},p={DegreeOfParallelism}")
        {
            return false;
        }

        if (!TryDecode(parts[3], out var salt))
        {
            return false;
        }

        if (salt.Length != SaltSize)
        {
            CryptographicOperations.ZeroMemory(salt);
            return false;
        }

        if (!TryDecode(parts[4], out var expectedHash))
        {
            CryptographicOperations.ZeroMemory(salt);
            return false;
        }

        if (expectedHash.Length != HashSize)
        {
            CryptographicOperations.ZeroMemory(salt);
            CryptographicOperations.ZeroMemory(expectedHash);
            return false;
        }

        var passwordBytes = Encoding.UTF8.GetBytes(password);
        try
        {
            var actualHash = await DeriveAsync(passwordBytes, salt);
            try
            {
                return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
            }
            finally
            {
                CryptographicOperations.ZeroMemory(actualHash);
                CryptographicOperations.ZeroMemory(expectedHash);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(passwordBytes);
            CryptographicOperations.ZeroMemory(salt);
        }
    }

    private static async Task<byte[]> DeriveAsync(byte[] password, byte[] salt)
    {
        using var argon2 = new Argon2id(password)
        {
            Salt = salt,
            MemorySize = MemorySizeKiB,
            Iterations = Iterations,
            DegreeOfParallelism = DegreeOfParallelism
        };
        return await argon2.GetBytesAsync(HashSize);
    }

    private static string Encode(byte[] value) => Convert.ToBase64String(value).TrimEnd('=');

    private static bool TryDecode(string value, out byte[] decoded)
    {
        decoded = [];
        if (value.Any(character => !(char.IsAsciiLetterOrDigit(character) || character is '+' or '/')))
        {
            return false;
        }

        try
        {
            decoded = Convert.FromBase64String(value + new string('=', (4 - value.Length % 4) % 4));
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }
}

public static class TotpSecretProtector
{
    private const int KeySize = 32;
    private const int NonceSize = 12;
    private const int TagSize = 16;

    public static string Protect(ReadOnlySpan<byte> secret, string? base64Key)
    {
        var key = ParseKey(base64Key);
        var nonce = RandomNumberGenerator.GetBytes(NonceSize);
        var ciphertext = new byte[secret.Length];
        var tag = new byte[TagSize];
        try
        {
            using var aes = new AesGcm(key, TagSize);
            aes.Encrypt(nonce, secret, ciphertext, tag);
            return string.Join('.', "v1", Convert.ToBase64String(nonce), Convert.ToBase64String(ciphertext), Convert.ToBase64String(tag));
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            CryptographicOperations.ZeroMemory(nonce);
            CryptographicOperations.ZeroMemory(ciphertext);
            CryptographicOperations.ZeroMemory(tag);
        }
    }

    public static byte[] Unprotect(string protectedSecret, string? base64Key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(protectedSecret);
        var parts = protectedSecret.Split('.');
        if (parts.Length != 4 || parts[0] != "v1")
        {
            throw new CryptographicException("The encrypted TOTP secret has an unsupported format.");
        }

        var key = ParseKey(base64Key);
        byte[]? nonce = null;
        byte[]? ciphertext = null;
        byte[]? tag = null;
        byte[]? plaintext = null;
        try
        {
            nonce = Convert.FromBase64String(parts[1]);
            ciphertext = Convert.FromBase64String(parts[2]);
            tag = Convert.FromBase64String(parts[3]);
            if (nonce.Length != NonceSize || tag.Length != TagSize)
            {
                throw new CryptographicException("The encrypted TOTP secret is malformed.");
            }

            plaintext = new byte[ciphertext.Length];
            using var aes = new AesGcm(key, TagSize);
            aes.Decrypt(nonce, ciphertext, tag, plaintext);
            return plaintext;
        }
        catch (CryptographicException)
        {
            if (plaintext is not null)
            {
                CryptographicOperations.ZeroMemory(plaintext);
            }

            throw;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(key);
            if (nonce is not null) CryptographicOperations.ZeroMemory(nonce);
            if (ciphertext is not null) CryptographicOperations.ZeroMemory(ciphertext);
            if (tag is not null) CryptographicOperations.ZeroMemory(tag);
        }
    }

    private static byte[] ParseKey(string? base64Key)
    {
        if (string.IsNullOrWhiteSpace(base64Key))
        {
            throw new InvalidOperationException("Admin:TotpEncryptionKey must be configured as a base64-encoded 32-byte key.");
        }

        byte[] key;
        try
        {
            key = Convert.FromBase64String(base64Key);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException("Admin:TotpEncryptionKey must be valid base64.", exception);
        }

        if (key.Length != KeySize)
        {
            CryptographicOperations.ZeroMemory(key);
            throw new InvalidOperationException("Admin:TotpEncryptionKey must decode to exactly 32 bytes.");
        }

        return key;
    }
}
