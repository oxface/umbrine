using Gloaming.ActorIdentity.AspNetCore;
using Gloaming.Tenancy;
using Gloaming.Tenancy.AspNetCore;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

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
        var (status, code) = exception switch
        {
            HttpTenantResolutionException or TenantRequiredException => (403, "access.denied"),
            HttpActorResolutionException => (403, "identity.unresolved"),
            InvalidPageException => (422, "collection.page.invalid"),
            OrganizationInferenceSettingConflictException => (409, "inference.settings.conflict"),
            OrganizationInferenceSettingValidationException => (
                422,
                "inference.settings.reason-required"
            ),
            BadHttpRequestException => (400, "request.invalid"),
            AntiforgeryValidationException => (400, "request.csrf"),
            _ => (500, "operation.failed"),
        };
        await Results
            .Problem(statusCode: status, title: code, type: $"urn:umbrine:problem:{code}")
            .ExecuteAsync(context);
        return true;
    }
}
