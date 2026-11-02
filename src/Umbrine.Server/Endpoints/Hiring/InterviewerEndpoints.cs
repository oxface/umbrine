using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewerEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var registry = organization
            .MapGroup("/hiring/interviewers")
            .WithTags("Hiring")
            .ProducesProblem(422);
        registry
            .MapGet(
                "/",
                (
                    string organizationSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25,
                    string? search = null,
                    string? state = null,
                    bool descending = false
                ) =>
                    service.ListAsync(
                        new(pageIndex, pageSize),
                        search,
                        state,
                        descending,
                        cancellationToken
                    )
            )
            .WithName("ListInterviewers");
        registry
            .MapGet(
                "/registration-candidates",
                (
                    string organizationSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25,
                    string? search = null
                ) =>
                    service.ListRegistrationCandidatesAsync(
                        new(pageIndex, pageSize),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListInterviewerRegistrationCandidates");
        registry
            .MapGet(
                "/qualification-source/{criterionSlug}/{revision:int}",
                (
                    string organizationSlug,
                    string criterionSlug,
                    int revision,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.GetQualificationSourceAsync(criterionSlug, revision, cancellationToken)
            )
            .WithName("GetInterviewerQualificationSource");
        registry
            .MapGet(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.GetExpertiseAsync(personSlug, cancellationToken)
            )
            .WithName("GetInterviewerExpertise");
        registry
            .MapGet(
                "/{personSlug}/history",
                (
                    string organizationSlug,
                    string personSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25
                ) =>
                    service.GetExpertiseHistoryAsync(
                        personSlug,
                        new(pageIndex, pageSize),
                        cancellationToken
                    )
            )
            .WithName("GetInterviewerExpertiseHistory");
        var writes = registry
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409);
        writes
            .MapPost(
                "/",
                (
                    string organizationSlug,
                    RegisterInterviewer request,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.RegisterAsync(request, cancellationToken)
            )
            .WithName("RegisterInterviewer");
        writes
            .MapPut(
                "/{personSlug}",
                (
                    string organizationSlug,
                    string personSlug,
                    SaveInterviewerExpertise request,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.SaveExpertiseAsync(personSlug, request, cancellationToken)
            )
            .WithName("SaveInterviewerExpertise");
    }
}
