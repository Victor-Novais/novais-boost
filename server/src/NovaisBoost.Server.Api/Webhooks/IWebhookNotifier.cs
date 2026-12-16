using NovaisBoost.Server.Data;

namespace NovaisBoost.Server.Api.Webhooks;

public interface IWebhookNotifier
{
    Task<bool> NotifyAsync(AlertRecord alert, string protectedUrl, CancellationToken cancellationToken);
}
