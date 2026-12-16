using System.Data.Common;
using System.Net;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Security;

public static class AdminAuthEndpoints
{
    private static readonly TimeSpan LoginWindow = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan LoginLockout = TimeSpan.FromMinutes(15);
    private static readonly TimeSpan ChallengeLifetime = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(8);
    private const int FailedAttemptLimit = 5;
    private const string DummyPasswordHash = "$argon2id$v=19$m=65536,t=3,p=2$AAAAAAAAAAAAAAAAAAAAAA$AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA";

    public static IEndpointRouteBuilder MapAdminAuthEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/api/auth/login", LoginAsync)
            .AllowAnonymous()
            .WithName("AdminPasswordLogin")
            .WithSummary("Valida a senha do administrador e inicia a etapa TOTP")
            .Accepts<AdminPasswordRequest>("application/json")
            .Produces<AdminChallengeResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status423Locked, "application/problem+json")
            .ProducesProblem(StatusCodes.Status429TooManyRequests, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");
        endpoints.MapPost("/api/auth/totp", VerifyTotpAsync)
            .AllowAnonymous()
            .WithName("AdminTotpLogin")
            .WithSummary("Valida o TOTP de uso único e cria uma sessão administrativa")
            .Accepts<AdminTotpRequest>("application/json")
            .Produces<AdminSessionResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest, "application/problem+json")
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status423Locked, "application/problem+json")
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable, "application/problem+json");
        endpoints.MapPost("/api/auth/logout", LogoutAsync)
            .WithName("AdminLogout")
            .WithSummary("Encerra a sessão administrativa atual")
            .Produces(StatusCodes.Status204NoContent)
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json")
            .ProducesProblem(StatusCodes.Status403Forbidden, "application/problem+json");
        endpoints.MapGet("/api/me", GetCurrentAdmin)
            .WithName("GetCurrentAdmin")
            .WithSummary("Retorna a identidade e o token CSRF da sessão atual")
            .Produces<AdminIdentityResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status401Unauthorized, "application/problem+json");
        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        HttpContext context,
        AdminPasswordRequest request,
        NovaisBoostDbContext database,
        IConfiguration configuration,
        IRequestRateLimiter rateLimiter,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request is null || string.IsNullOrWhiteSpace(request.Email) || request.Email.Length > 254 ||
            string.IsNullOrWhiteSpace(request.Password) || request.Password.Length > 1_024)
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_request", "Informe o e-mail e a senha.");
        }

        var partition = ClientIpPartition(context.Request);
        var decision = rateLimiter.TryAcquire($"admin-login:{partition}", 20, LoginWindow, timeProvider.GetUtcNow());
        if (!decision.Allowed)
        {
            context.Response.Headers.RetryAfter = Math.Max(1, (int)Math.Ceiling(decision.RetryAfter.TotalSeconds))
                .ToString(System.Globalization.CultureInfo.InvariantCulture);
            return Problem(StatusCodes.Status429TooManyRequests, "rate_limited", "Muitas tentativas. Aguarde antes de tentar novamente.");
        }

        var email = request.Email.Trim().ToLowerInvariant();
        var now = timeProvider.GetUtcNow();
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var admin = await database.AdminUsers.FromSqlInterpolated(
                $"SELECT * FROM admin_users WHERE email = {email} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (admin is null)
        {
            await transaction.CommitAsync(cancellationToken);
            _ = await AdminPasswordHasher.VerifyAsync(request.Password, DummyPasswordHash);
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "E-mail ou senha inválidos.");
        }

        if (admin.LockedUntil is { } lockedUntil)
        {
            if (lockedUntil > now)
            {
                await transaction.CommitAsync(cancellationToken);
                return Locked(context, lockedUntil - now);
            }

            admin.LockedUntil = null;
            admin.FailedAttempts = 0;
        }

        if (!await AdminPasswordHasher.VerifyAsync(request.Password, admin.PasswordHash))
        {
            RegisterFailure(admin, now);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return admin.LockedUntil is { } lockUntil
                ? Locked(context, lockUntil - now)
                : Problem(StatusCodes.Status401Unauthorized, "unauthorized", "E-mail ou senha inválidos.");
        }

        if (string.IsNullOrWhiteSpace(admin.TotpSecretEnc) ||
            string.IsNullOrWhiteSpace(configuration["Admin:TotpEncryptionKey"]))
        {
            await transaction.CommitAsync(cancellationToken);
            return Problem(StatusCodes.Status503ServiceUnavailable, "auth_not_configured", "A autenticação em duas etapas não está configurada.");
        }

        var challengeToken = AdminSessionSecurity.NewOpaqueToken();
        var challenge = new AdminLoginChallengeRecord
        {
            Id = Guid.NewGuid(),
            AdminId = admin.Id,
            TokenHash = AdminSessionSecurity.HashToken(challengeToken),
            ExpiresAt = now + ChallengeLifetime
        };
        await database.AdminLoginChallenges
            .Where(row => row.AdminId == admin.Id && (row.ExpiresAt <= now || row.ConsumedAt != null))
            .ExecuteDeleteAsync(cancellationToken);
        database.AdminLoginChallenges.Add(challenge);
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Results.Ok(new AdminChallengeResponse(challengeToken));
    }

    private static async Task<IResult> VerifyTotpAsync(
        HttpContext context,
        AdminTotpRequest request,
        NovaisBoostDbContext database,
        IConfiguration configuration,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (request is null || request.ChallengeToken is null || request.ChallengeToken.Length != 43 ||
            request.Code is null || request.Code.Length != 6 || request.Code.Any(character => !char.IsAsciiDigit(character)))
        {
            return Problem(StatusCodes.Status400BadRequest, "invalid_request", "Informe o código de seis dígitos.");
        }

        var now = timeProvider.GetUtcNow();
        var challengeHash = AdminSessionSecurity.HashToken(request.ChallengeToken);
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        var challenge = await database.AdminLoginChallenges.FromSqlInterpolated(
                $"SELECT * FROM admin_login_challenges WHERE token_hash = {challengeHash} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (challenge is null || challenge.ConsumedAt is not null || challenge.ExpiresAt <= now)
        {
            await transaction.CommitAsync(cancellationToken);
            return Problem(StatusCodes.Status401Unauthorized, "challenge_invalid", "A etapa de senha expirou. Entre novamente.");
        }

        var admin = await database.AdminUsers.FromSqlInterpolated(
                $"SELECT * FROM admin_users WHERE id = {challenge.AdminId} FOR UPDATE")
            .SingleOrDefaultAsync(cancellationToken);
        if (admin is null)
        {
            challenge.ConsumedAt = now;
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return Problem(StatusCodes.Status401Unauthorized, "challenge_invalid", "A etapa de senha expirou. Entre novamente.");
        }

        if (admin.LockedUntil is { } lockedUntil && lockedUntil > now)
        {
            await transaction.CommitAsync(cancellationToken);
            return Locked(context, lockedUntil - now);
        }

        byte[] secret;
        try
        {
            secret = TotpSecretProtector.Unprotect(admin.TotpSecretEnc ?? string.Empty, configuration["Admin:TotpEncryptionKey"]);
        }
        catch (Exception exception) when (exception is CryptographicException or InvalidOperationException or FormatException)
        {
            await transaction.CommitAsync(cancellationToken);
            return Problem(StatusCodes.Status503ServiceUnavailable, "auth_not_configured", "A autenticação em duas etapas não está disponível.");
        }

        long acceptedStep;
        bool isValid;
        try
        {
            isValid = AdminTotp.TryGetAcceptedStep(secret, request.Code, now, admin.LastTotpStep, out acceptedStep);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(secret);
        }

        if (!isValid)
        {
            RegisterFailure(admin, now);
            await database.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return admin.LockedUntil is { } lockUntil
                ? Locked(context, lockUntil - now)
                : Problem(StatusCodes.Status401Unauthorized, "unauthorized", "O código de autenticação é inválido.");
        }

        var sessionToken = AdminSessionSecurity.NewOpaqueToken();
        var sessionExpires = now + SessionLifetime;
        admin.FailedAttempts = 0;
        admin.LockedUntil = null;
        admin.LastTotpStep = acceptedStep;
        challenge.ConsumedAt = now;
        await database.AdminAuthSessions
            .Where(row => row.ExpiresAt <= now || row.RevokedAt != null)
            .ExecuteDeleteAsync(cancellationToken);
        database.AdminAuthSessions.Add(new AdminAuthSessionRecord
        {
            Id = Guid.NewGuid(),
            AdminId = admin.Id,
            TokenHash = AdminSessionSecurity.HashToken(sessionToken),
            CreatedAt = now,
            ExpiresAt = sessionExpires
        });
        database.AuditLog.Add(new AuditLogRecord
        {
            Id = Guid.NewGuid(),
            At = now,
            AdminId = admin.Id,
            Action = "admin.login",
            Target = admin.Id.ToString("D"),
            Details = "{}"
        });
        await database.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        context.Response.Cookies.Append(AdminSessionSecurity.CookieName, sessionToken, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/",
            Expires = sessionExpires,
            IsEssential = true
        });
        return Results.Ok(new AdminSessionResponse(AdminSessionSecurity.CreateCsrfToken(sessionToken)));
    }

    private static async Task<IResult> LogoutAsync(
        HttpContext context,
        NovaisBoostDbContext database,
        TimeProvider timeProvider,
        CancellationToken cancellationToken)
    {
        if (context.Items[AdminSessionMiddleware.SessionContextKey] is not AdminSessionContext session)
        {
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "A sessão expirou. Entre novamente.");
        }

        var record = await database.AdminAuthSessions.SingleOrDefaultAsync(row => row.Id == session.SessionId, cancellationToken);
        if (record is not null && record.RevokedAt is null)
        {
            var now = timeProvider.GetUtcNow();
            record.RevokedAt = now;
            database.AuditLog.Add(new AuditLogRecord
            {
                Id = Guid.NewGuid(),
                At = now,
                AdminId = session.AdminId,
                Action = "admin.logout",
                Target = session.AdminId.ToString("D"),
                Details = "{}"
            });
            await database.SaveChangesAsync(cancellationToken);
        }

        context.Response.Cookies.Delete(AdminSessionSecurity.CookieName, new CookieOptions
        {
            HttpOnly = true,
            Secure = true,
            SameSite = SameSiteMode.Strict,
            Path = "/"
        });
        return Results.NoContent();
    }

    private static IResult GetCurrentAdmin(HttpContext context)
    {
        if (context.Items[AdminSessionMiddleware.SessionContextKey] is not AdminSessionContext session)
        {
            return Problem(StatusCodes.Status401Unauthorized, "unauthorized", "A sessão expirou. Entre novamente.");
        }

        return Results.Ok(new AdminIdentityResponse(session.Email, AdminSessionSecurity.CreateCsrfToken(session.Token)));
    }

    private static void RegisterFailure(AdminUserRecord admin, DateTimeOffset now)
    {
        admin.FailedAttempts = Math.Min(admin.FailedAttempts + 1, FailedAttemptLimit);
        if (admin.FailedAttempts >= FailedAttemptLimit)
        {
            admin.LockedUntil = now + LoginLockout;
        }
    }

    private static IResult Locked(HttpContext context, TimeSpan remaining)
    {
        var seconds = Math.Max(1, (int)Math.Ceiling(remaining.TotalSeconds));
        context.Response.Headers.RetryAfter = seconds.ToString(System.Globalization.CultureInfo.InvariantCulture);
        return Problem(StatusCodes.Status423Locked, "account_locked", "A conta foi bloqueada por 15 minutos após várias tentativas.");
    }

    private static string ClientIpPartition(HttpRequest request)
    {
        var forwarded = request.Headers["CF-Connecting-IP"].ToString();
        return IPAddress.TryParse(forwarded, out var address) ? address.ToString() : "unknown";
    }

    private static IResult Problem(int status, string type, string title) =>
        Results.Problem(statusCode: status, type: $"https://novais.invalid/problems/{type}", title: title);
}

public sealed record AdminPasswordRequest(string Email, string Password);
public sealed record AdminTotpRequest(string ChallengeToken, string Code);
public sealed record AdminChallengeResponse(string ChallengeToken);
public sealed record AdminSessionResponse(string CsrfToken);
public sealed record AdminIdentityResponse(string Email, string CsrfToken);
