using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Inference.Allowance;

namespace Umbrine.Workforce;

internal sealed class OperationsExceptionHandler(IProblemDetailsService problems)
    : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        var (status, code) = exception switch
        {
            AllowancePolicyConflictException or DbUpdateConcurrencyException => (
                409,
                "allowance-conflict"
            ),
            AllowancePolicyValidationException => (422, "invalid-allowance"),
            OrganizationAvailabilityConflictException => (409, "organization.availability.stale"),
            OperatorWriteConflictException => (409, "record.conflict"),
            SupportSessionNotFoundException => (404, "support.session-not-found"),
            InvalidPageException => (422, "collection.page.invalid"),
            AccessValidationException validation => (422, validation.Code),
            AntiforgeryValidationException => (400, "request.csrf"),
            BadHttpRequestException => (400, "invalid-request"),
            _ => (500, "unexpected-error"),
        };
        context.Response.StatusCode = status;
        return await problems.TryWriteAsync(
            new ProblemDetailsContext
            {
                HttpContext = context,
                Exception = exception,
                ProblemDetails = new() { Status = status, Type = $"urn:umbrine:problem:{code}" },
            }
        );
    }
}
