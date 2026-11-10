using Umbrine.Hiring.Contracts.Interviews;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class InterviewConductEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPut(
                "/{interviewSlug}/clock",
                (
                    string organizationSlug,
                    string interviewSlug,
                    ChangeInterviewClock request,
                    IInterviewSessionConduct service,
                    CancellationToken cancellationToken
                ) => service.ChangeClockAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("ChangeInterviewClock");
        writes
            .MapPut(
                "/{interviewSlug}/reference",
                (
                    string organizationSlug,
                    string interviewSlug,
                    UpdateInterviewReference request,
                    IInterviewSessionConduct service,
                    CancellationToken cancellationToken
                ) => service.UpdateReferenceAsync(interviewSlug, request, cancellationToken)
            )
            .WithName("UpdateInterviewReference");
    }
}
