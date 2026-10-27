using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Server.Endpoints.Personnel;

internal sealed class PersonnelExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int Status, string Title)? problem = exception switch
        {
            PersonnelConflictException => (
                409,
                "This record changed. Refresh before trying again."
            ),
            PersonnelValidationException validation => (422, validation.Message),
            PersonNotFoundException => (404, "This person record is unavailable."),
            _ => null,
        };
        if (problem is not { } error)
            return false;

        await Results.Problem(statusCode: error.Status, title: error.Title).ExecuteAsync(context);
        return true;
    }
}
