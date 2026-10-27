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
        (int Status, string Title)? problem = exception switch
        {
            AccessDeniedException => (
                403,
                "You do not have access to this organization or operation."
            ),
            OrganizationSlugUnavailableException => (
                409,
                "This organization address is already in use. Choose another."
            ),
            AccessConflictException => (409, "This record changed. Refresh before trying again."),
            AccessValidationException validation => (422, validation.Message),
            _ => null,
        };
        if (problem is not { } error)
            return false;

        await Results.Problem(statusCode: error.Status, title: error.Title).ExecuteAsync(context);
        return true;
    }
}
