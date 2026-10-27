using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;

namespace Umbrine.Server.Http;

// Last handler: HTTP/admission errors and the sanitized fallback, without module dependencies.
internal sealed class RequestExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var (status, title) = exception switch
        {
            HttpTenantResolutionException or TenantRequiredException => (
                403,
                "You do not have access to this organization or operation."
            ),
            HttpActorResolutionException => (403, "Your account could not be resolved."),
            BadHttpRequestException => (400, "The request payload is invalid."),
            AntiforgeryValidationException => (400, "Refresh this page before trying again."),
            _ => (500, "The operation could not be completed."),
        };
        await Results.Problem(statusCode: status, title: title).ExecuteAsync(context);
        return true;
    }
}
