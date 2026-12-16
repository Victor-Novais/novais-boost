using System.Data.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Security;

public sealed record AdminSessionContext(Guid SessionId, Guid AdminId, string Email, string Token);

public sealed class AdminSessionMiddleware(RequestDelegate next)
{
    public static readonly object SessionContextKey = new();

    public async Task InvokeAsync(HttpContext context, NovaisBoostDbContext database, TimeProvider timeProvider)
    {
        var path = context.Request.Path;
        if (!path.StartsWithSegments("/api") || IsPublicAuthRoute(context.Request.Method, path))
        {
            await next(context);
            return;
        }

        if (!context.Request.Cookies.TryGetValue(AdminSessionSecurity.CookieName, out var token) || token.Length != 43)
        {
            await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, "unauthorized", "É necessário entrar no painel.");
            return;
        }

        AdminAuthSessionRecord? session;
        AdminUserRecord? admin;
        try
        {
            var tokenHash = AdminSessionSecurity.HashToken(token);
            session = await database.AdminAuthSessions.AsNoTracking()
                .SingleOrDefaultAsync(row => row.TokenHash == tokenHash, context.RequestAborted);
            var now = timeProvider.GetUtcNow();
            if (session is null || session.RevokedAt is not null || session.ExpiresAt <= now)
            {
                await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, "unauthorized", "A sessão expirou. Entre novamente.");
                return;
            }

            admin = await database.AdminUsers.AsNoTracking()
                .SingleOrDefaultAsync(row => row.Id == session.AdminId, context.RequestAborted);
        }
        catch (DbException)
        {
            await WriteProblemAsync(context, StatusCodes.Status503ServiceUnavailable, "auth_unavailable", "A autenticação não está disponível agora.");
            return;
        }

        if (admin is null)
        {
            await WriteProblemAsync(context, StatusCodes.Status401Unauthorized, "unauthorized", "A sessão expirou. Entre novamente.");
            return;
        }

        context.Items[SessionContextKey] = new AdminSessionContext(session.Id, admin.Id, admin.Email, token);
        if (!HttpMethods.IsGet(context.Request.Method) &&
            !HttpMethods.IsHead(context.Request.Method) &&
            !HttpMethods.IsOptions(context.Request.Method) &&
            !AdminSessionSecurity.IsValidCsrfToken(token, context.Request.Headers[AdminSessionSecurity.CsrfHeaderName]))
        {
            await WriteProblemAsync(context, StatusCodes.Status403Forbidden, "csrf_invalid", "A validação de segurança da solicitação falhou.");
            return;
        }

        await next(context);
    }

    private static bool IsPublicAuthRoute(string method, PathString path) =>
        HttpMethods.IsPost(method) && (path == "/api/auth/login" || path == "/api/auth/totp");

    internal static async Task WriteProblemAsync(HttpContext context, int status, string type, string title)
    {
        context.Response.StatusCode = status;
        context.Response.ContentType = "application/problem+json";
        await Results.Problem(statusCode: status, type: $"https://novais.invalid/problems/{type}", title: title)
            .ExecuteAsync(context);
    }
}
