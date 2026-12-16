using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace NovaisBoost.Server.Api.Security;

public static class AdminTotp
{
    private const long TimeStepSeconds = 30;
    private const int CodeDigits = 6;

    public static bool TryGetAcceptedStep(ReadOnlySpan<byte> secret, string code, DateTimeOffset now, long? lastAcceptedStep, out long acceptedStep)
    {
        acceptedStep = -1;
        if (secret.Length < 16 || code.Length != CodeDigits || code.Any(character => !char.IsAsciiDigit(character)))
        {
            return false;
        }

        var currentStep = now.ToUnixTimeSeconds() / TimeStepSeconds;
        var supplied = Encoding.ASCII.GetBytes(code);
        Span<byte> candidateBytes = stackalloc byte[CodeDigits];
        try
        {
            for (var offset = -1; offset <= 1; offset++)
            {
                var step = currentStep + offset;
                if (step < 0 || lastAcceptedStep is { } previous && step <= previous)
                {
                    continue;
                }

                var candidate = Generate(secret, step);
                Encoding.ASCII.GetBytes(candidate, candidateBytes);
                if (CryptographicOperations.FixedTimeEquals(supplied, candidateBytes))
                {
                    acceptedStep = step;
                    return true;
                }
            }

            return false;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(supplied);
            CryptographicOperations.ZeroMemory(candidateBytes);
        }
    }

    public static string Generate(ReadOnlySpan<byte> secret, long step)
    {
        Span<byte> counter = stackalloc byte[sizeof(long)];
        BinaryPrimitives.WriteInt64BigEndian(counter, step);
        // RFC 6238 authenticator interoperability uses HMAC-SHA1 for the existing otpauth provisioning URI.
#pragma warning disable CA5350
        var hash = HMACSHA1.HashData(secret, counter);
#pragma warning restore CA5350
        try
        {
            var offset = hash[^1] & 0x0f;
            var binary = ((hash[offset] & 0x7f) << 24) |
                         ((hash[offset + 1] & 0xff) << 16) |
                         ((hash[offset + 2] & 0xff) << 8) |
                         (hash[offset + 3] & 0xff);
            return (binary % 1_000_000).ToString("D6", CultureInfo.InvariantCulture);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(hash);
            CryptographicOperations.ZeroMemory(counter);
        }
    }
}
