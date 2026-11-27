using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Handbook.Contracts;

namespace Umbrine.Server.Endpoints.Handbook;

internal sealed class HandbookExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int Status, string Code)? problem = exception switch
        {
            HandbookDraftUnavailableException => (503, "handbook.assistant.unavailable"),
            HandbookPageNotFoundException => (404, "handbook.page.not-found"),
            HandbookConflictException conflict => (409, conflict.Code),
            HandbookValidationException validation => (422, validation.Code),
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
