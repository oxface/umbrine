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
            AccessConflictException or OperatorWriteConflictException => (409, "record.conflict"),
            SupportSessionNotFoundException => (404, "support.session-not-found"),
            AccessLimitExceededException limit => (429, limit.Code),
            OrganizationStructureRetirementBlockedException => (
                422,
                OrganizationStructureRetirementBlockedException.Code
            ),
            AccessValidationException validation => (422, validation.Code),
            _ => null,
        };
        if (problem is not { } error)
            return false;

        var extensions =
            exception is OrganizationStructureRetirementBlockedException blocked
            && blocked.References.Count > 0
                ? new Dictionary<string, object?>
                {
                    ["ownershipReferences"] = blocked.References,
                    ["hasMoreOwnershipReferences"] = blocked.HasMore,
                }
                : null;
        await Results
            .Problem(
                statusCode: error.Status,
                title: error.Code,
                type: $"urn:umbrine:problem:{error.Code}",
                extensions: extensions
            )
            .ExecuteAsync(context);
        return true;
    }
}
