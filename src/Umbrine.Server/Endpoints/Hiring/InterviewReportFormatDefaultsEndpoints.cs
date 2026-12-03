using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewReportFormatDefaultsEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var defaults = organization
            .MapGroup("/hiring/interview-report-format-defaults")
            .WithTags("Hiring")
            .ProducesProblem(403);
        var writes = defaults
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422);
        defaults
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IInterviewReportFormatDefaults service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetInterviewReportFormatDefaults");
        writes
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveInterviewReportFormatDefaults request,
                    IInterviewReportFormatDefaults service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(request, cancellationToken)
            )
            .WithName("SaveInterviewReportFormatDefaults");
    }
}
