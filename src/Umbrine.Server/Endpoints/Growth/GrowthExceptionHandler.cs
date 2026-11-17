using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Growth.Contracts;

namespace Umbrine.Server.Endpoints.Growth;

internal sealed class GrowthExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int Status, string Code)? problem = exception switch
        {
            ObjectiveAssistanceUnavailableException
            or PerformanceReviewAssistanceUnavailableException
            or GrowthPlanningAssistanceUnavailableException => (503, "inference.unavailable"),
            GrowthConflictException => (409, "record.conflict"),
            GrowthValidationException validation => (422, validation.Code),
            GrowthNotFoundException => (404, "growth.record.not-found"),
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
