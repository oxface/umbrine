using Microsoft.AspNetCore.Diagnostics;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.OpeningTypes;
using Umbrine.Inference.Allowance;

namespace Umbrine.Server.Endpoints.Hiring;

internal sealed class HiringExceptionHandler : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext context,
        Exception exception,
        CancellationToken cancellationToken
    )
    {
        (int Status, string Code)? problem = exception switch
        {
            InterviewReportCompletionNotFoundException => (
                404,
                "hiring.report.completion-not-found"
            ),
            InterviewSessionNotFoundException => (404, "hiring.interview.not-found"),
            CandidateNotFoundException => (404, "hiring.candidate.not-found"),
            ConsiderationNotFoundException => (404, "hiring.consideration.not-found"),
            HiringConflictException => (409, "record.conflict"),
            HiringValidationException validation => (422, validation.Code),
            InterviewContentNotFoundException => (404, "hiring.content.not-found"),
            CriterionNotFoundException => (404, "hiring.criterion.not-found"),
            OpeningNotFoundException => (404, "hiring.opening.not-found"),
            OpeningTypeNotFoundException => (404, "hiring.opening-type.not-found"),
            AuthoringUnavailableException failure => (503, failure.Code),
            InferenceAllowanceException failure => (
                failure.Code == "inference.input-too-large" ? 422 : 429,
                failure.Code
            ),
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
