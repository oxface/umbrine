using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class OpeningInterviewerEndpoints
{
    internal static void Map(RouteGroupBuilder openings, RouteGroupBuilder writes)
    {
        openings
            .MapGet(
                "/{openingSlug}/interviewers",
                (
                    string organizationSlug,
                    string openingSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.GetPoolAsync(openingSlug, cancellationToken)
            )
            .WithName("GetOpeningInterviewerPool");
        openings
            .MapGet(
                "/{openingSlug}/interviewer-candidates",
                (
                    string organizationSlug,
                    string openingSlug,
                    IInterviewersService service,
                    CancellationToken cancellationToken,
                    int pageIndex = 0,
                    int pageSize = 25,
                    string? search = null
                ) =>
                    service.ListCandidatesAsync(
                        openingSlug,
                        new(pageIndex, pageSize),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListOpeningInterviewerCandidates");
        writes
            .MapPut(
                "/{openingSlug}/interviewers",
                (
                    string organizationSlug,
                    string openingSlug,
                    SaveOpeningInterviewerPool request,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.SavePoolAsync(openingSlug, request, cancellationToken)
            )
            .WithName("SaveOpeningInterviewerPool");
        writes
            .MapPost(
                "/{openingSlug}/interviewers/registrations",
                (
                    string organizationSlug,
                    string openingSlug,
                    RegisterOpeningInterviewers request,
                    IInterviewersService service,
                    CancellationToken cancellationToken
                ) => service.RegisterPoolMembersAsync(openingSlug, request, cancellationToken)
            )
            .WithName("RegisterOpeningInterviewers");
    }
}
