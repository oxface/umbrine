using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Access.Contracts;

namespace Umbrine.Server.Endpoints.Access;

internal sealed class AccessExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int Status, string Code)? problem = exception switch
        {
            AccessDeniedException => (403, "access.denied"),
            OrganizationSlugUnavailableException => (409, "organization.slug.unavailable"),
            AccessConflictException => (409, "record.conflict"),
            AccessValidationException validation => (422, validation.Code),
            _ => null,
        };
        if (problem is not { } error)
            return false;

        await Results
            .Problem(
                statusCode: error.Status,
                title: error.Code,
                type: $"urn:umbrine:problem:{error.Code}"
            )
            .ExecuteAsync(context);
        return true;
    }
}
