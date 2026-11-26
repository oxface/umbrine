using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Inference.Allowance;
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
        (int Status, string Code)? problem = exception switch
        {
            PersonAccountConflictException conflict => (409, conflict.Code),
            PersonnelConflictException => (409, "record.conflict"),
            PersonnelValidationException validation => (422, validation.Code),
            AbsenceNotFoundException => (404, "personnel.absence.not-found"),
            ChecklistDraftUnavailableException => (503, "inference.failed"),
            InferenceAllowanceException failure => (
                failure.Code == "inference.input-too-large" ? 422 : 429,
                failure.Code
            ),
            ChecklistNotFoundException => (404, "personnel.checklist.not-found"),
            ProbationNotFoundException => (404, "personnel.probation.not-found"),
            PersonNotFoundException => (404, "personnel.person.not-found"),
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
