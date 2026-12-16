using System.Net;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using NovaisBoost.Core;
using NovaisBoost.Server.Api.Installations;

namespace NovaisBoost.Server.Api.Security;

public sealed class ApiRequestGuardMiddleware(
    RequestDelegate next,
    IRequestRateLimiter rateLimiter,
    IInstallationTokenProtector tokenProtector,
    TimeProvider timeProvider)
{
    public const int MaximumRequestBodyBytes = RunReportValidator.MaximumPayloadBytes;
    private static readonly TimeSpan InstallationRegistrationWindow = TimeSpan.FromHours(1);
    private static readonly TimeSpan InstallationSubmissionWindow = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan IpSubmissionWindow = TimeSpan.FromHours(1);

    public async Task InvokeAsync(HttpContext context, IInstallationTokenStore installations, IInstallationRiskStore installationRisks)
    {
        if (await IsRateLimitedAsync(context, installations, installationRisks))
        {
            return;
        }

        var originalBody = context.Request.Body;
        var originalContentLength = context.Request.ContentLength;
        byte[]? bufferedBody = null;
        MemoryStream? replayBody = null;
        try
        {
            if (HasRequestBody(context.Request))
            {
                var sizeFeature = context.Features.Get<IHttpMaxRequestBodySizeFeature>();
                if (sizeFeature is { IsReadOnly: false })
                {
                    sizeFeature.MaxRequestBodySize = MaximumRequestBodyBytes;
                }

                if (context.Request.ContentLength > MaximumRequestBodyBytes)
                {
                    await WriteProblemAsync(
                        context,
                        StatusCodes.Status413PayloadTooLarge,
                        "payload_too_large",
                        "O corpo excede o limite de 1 MiB.");
                    return;
                }

                bufferedBody = await ReadBoundedBodyAsync(context.Request.Body, context.RequestAborted);
                if (bufferedBody is null)
                {
                    await WriteProblemAsync(
                        context,
                        StatusCodes.Status413PayloadTooLarge,
                        "payload_too_large",
                        "O corpo excede o limite de 1 MiB.");
                    return;
                }

                replayBody = new MemoryStream(bufferedBody, writable: false);
                context.Request.Body = replayBody;
                context.Request.ContentLength = bufferedBody.Length;
            }

            await next(context);
        }
        catch (BadHttpRequestException error) when (!context.Response.HasStarted)
        {
            var tooLarge = error.StatusCode == StatusCodes.Status413PayloadTooLarge;
            if (!tooLarge)
            {
                await RecordInvalidSchemaRiskAsync(context, installations, installationRisks);
            }

            await WriteProblemAsync(
                context,
                tooLarge ? StatusCodes.Status413PayloadTooLarge : StatusCodes.Status400BadRequest,
                tooLarge ? "payload_too_large" : "invalid_schema",
                tooLarge ? "O corpo excede o limite de 1 MiB." : "A solicitação JSON é inválida.");
        }
        catch (JsonException) when (!context.Response.HasStarted)
        {
            await RecordInvalidSchemaRiskAsync(context, installations, installationRisks);
            await WriteProblemAsync(
                context,
                StatusCodes.Status400BadRequest,
                "invalid_schema",
                "A solicitação JSON é inválida.");
        }
        finally
        {
            context.Request.Body = originalBody;
            context.Request.ContentLength = originalContentLength;
            replayBody?.Dispose();
            if (bufferedBody is not null)
            {
                CryptographicOperations.ZeroMemory(bufferedBody);
            }
        }
    }

    private async ValueTask<bool> IsRateLimitedAsync(
        HttpContext context,
        IInstallationTokenStore installations,
        IInstallationRiskStore installationRisks)
    {
        var method = context.Request.Method;
        var endpointName = context.GetEndpoint()?.Metadata.GetMetadata<IEndpointNameMetadata>()?.EndpointName;
        var ipPartition = ClientIpPartition(context.Request);
        var now = timeProvider.GetUtcNow();

        if (HttpMethods.IsPost(method) && endpointName == "RegisterInstallation")
        {
            var decision = rateLimiter.TryAcquire(
                $"install-ip:{ipPartition}",
                10,
                InstallationRegistrationWindow,
                now);
            return await RejectIfLimitedAsync(context, decision);
        }

        if (!IsSubmissionRoute(method, endpointName))
        {
            return false;
        }

        var ipDecision = rateLimiter.TryAcquire($"send-ip:{ipPartition}", 300, IpSubmissionWindow, now);
        if (await RejectIfLimitedAsync(context, ipDecision))
        {
            return true;
        }

        var installationLookup = await InstallationBearerAuthenticator.AuthenticateAsync(
            context,
            installations,
            tokenProtector,
            context.RequestAborted);
        if (installationLookup.Status != InstallationTokenLookupStatus.Active || installationLookup.Installation is null)
        {
            return false;
        }

        var installationDecision = rateLimiter.TryAcquire(
            $"send-install:{installationLookup.Installation.InstallationId:N}",
            30,
            InstallationSubmissionWindow,
            now);
        if (!installationDecision.Allowed)
        {
            await installationRisks.MarkRateLimitedAsync(installationLookup.Installation.InstallationId, now, context.RequestAborted);
        }

        return await RejectIfLimitedAsync(context, installationDecision);
    }

    private async ValueTask RecordInvalidSchemaRiskAsync(
        HttpContext context,
        IInstallationTokenStore installations,
        IInstallationRiskStore installationRisks)
    {
        var lookup = await InstallationBearerAuthenticator.AuthenticateAsync(
            context,
            installations,
            tokenProtector,
            context.RequestAborted);
        if (lookup.Status == InstallationTokenLookupStatus.Active && lookup.Installation is not null)
        {
            await installationRisks.RecordInvalidSchemaAsync(lookup.Installation.InstallationId, timeProvider.GetUtcNow(), context.RequestAborted);
        }
    }

    private static bool IsSubmissionRoute(string method, string? endpointName) =>
        HttpMethods.IsPost(method) && endpointName is "ReceiveReport" or "ReceiveErrorReport" or "StoreCommunityResults";

    private static string ClientIpPartition(HttpRequest request)
    {
        var header = request.Headers["CF-Connecting-IP"].ToString();
        return IPAddress.TryParse(header, out var address)
            ? address.ToString()
            : "unknown";
    }

    private static async ValueTask<bool> RejectIfLimitedAsync(HttpContext context, RateLimitDecision decision)
    {
        if (decision.Allowed)
        {
            return false;
        }

        var retryAfterSeconds = Math.Max(1, (int)Math.Ceiling(decision.RetryAfter.TotalSeconds));
        await WriteProblemAsync(
            context,
            StatusCodes.Status429TooManyRequests,
            "rate_limited",
            "O limite de solicitações foi atingido.",
            retryAfterSeconds);
        return true;
    }

    private static bool HasRequestBody(HttpRequest request) =>
        request.ContentLength is > 0 || request.Headers.TransferEncoding.Count > 0 ||
        HttpMethods.IsPost(request.Method) || HttpMethods.IsPut(request.Method) ||
        HttpMethods.IsPatch(request.Method) || HttpMethods.IsDelete(request.Method);

    private static async ValueTask<byte[]?> ReadBoundedBodyAsync(Stream input, CancellationToken cancellationToken)
    {
        using var buffer = new MemoryStream();
        var chunk = new byte[16_384];
        try
        {
            while (true)
            {
                var bytesRead = await input.ReadAsync(chunk, cancellationToken);
                if (bytesRead == 0)
                {
                    return buffer.ToArray();
                }

                if (buffer.Length + bytesRead > MaximumRequestBodyBytes)
                {
                    return null;
                }

                await buffer.WriteAsync(chunk.AsMemory(0, bytesRead), cancellationToken);
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(chunk);
            CryptographicOperations.ZeroMemory(buffer.GetBuffer().AsSpan(0, (int)buffer.Length));
        }
    }

    private static async Task WriteProblemAsync(
        HttpContext context,
        int statusCode,
        string type,
        string title,
        int? retryAfterSeconds = null)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        context.Response.Clear();
        if (retryAfterSeconds is { } retryAfter)
        {
            context.Response.Headers.RetryAfter = retryAfter.ToString(System.Globalization.CultureInfo.InvariantCulture);
        }

        var result = Results.Problem(
            statusCode: statusCode,
            type: $"https://novais.invalid/problems/{type}",
            title: title);
        await result.ExecuteAsync(context);
    }
}
