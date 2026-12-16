using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NovaisBoost.App.Telemetry;
using NovaisBoost.Core;

namespace NovaisBoost.App;

internal sealed record BetaInstallationToken(string Server, string InstallationId, string Value);

/// <summary>Stores the installation bearer only as a DPAPI CurrentUser-protected file.</summary>
internal sealed class BetaInstallationTokenStore(string path, IUserDataProtector? protector = null)
{
    private readonly IUserDataProtector _protector = protector ?? new DpapiCurrentUserProtector();
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    internal static string DefaultPath => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "NOVAIS boost", "beta", "installation-token.dat");

    internal void Save(BetaInstallationToken token)
    {
        ArgumentNullException.ThrowIfNull(token);
        if (!BetaInvitation.IsValidEndpoint(token.Server) || !Guid.TryParseExact(token.InstallationId, "D", out _) ||
            string.IsNullOrWhiteSpace(token.Value) || token.Value.Length > 256)
            throw new InvalidDataException("Invalid beta installation token record.");

        var plaintext = JsonSerializer.SerializeToUtf8Bytes(token, Json);
        byte[] protectedBytes;
        try { protectedBytes = _protector.Protect(plaintext); }
        finally { CryptographicOperations.ZeroMemory(plaintext); }

        var temporary = path + ".tmp";
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
            File.WriteAllBytes(temporary, protectedBytes);
            File.Move(temporary, path, overwrite: true);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(protectedBytes);
            if (File.Exists(temporary))
                File.Delete(temporary);
        }
    }

    internal BetaInstallationToken? Read(string server, string installationId)
    {
        if (!File.Exists(path))
            return null;

        var protectedBytes = File.ReadAllBytes(path);
        byte[] plaintext;
        try { plaintext = _protector.Unprotect(protectedBytes); }
        finally { CryptographicOperations.ZeroMemory(protectedBytes); }
        try
        {
            var token = JsonSerializer.Deserialize<BetaInstallationToken>(plaintext, Json);
            if (token is null || token.Server != server || token.InstallationId != installationId ||
                string.IsNullOrWhiteSpace(token.Value) || token.Value.Length > 256)
                return null;
            return token;
        }
        catch (JsonException)
        {
            return null;
        }
        finally
        {
            CryptographicOperations.ZeroMemory(plaintext);
        }
    }

    internal void Delete()
    {
        if (File.Exists(path))
            File.Delete(path);
    }
}
