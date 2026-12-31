using Microsoft.AspNetCore.Mvc;
using Umbrine.Projects.Contracts;

namespace Umbrine.Server.Endpoints.Projects;

internal static partial class ProjectsEndpoints
{
    private static void MapExpertRequests(RouteGroupBuilder projects, RouteGroupBuilder writes)
    {
        var reads = projects.MapGroup("/expert-requests");
        reads
            .MapGet(
                "/candidates",
                (
                    string organizationSlug,
                    string search,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.FindCandidatesAsync(search, cancellationToken)
            )
            .WithName("FindExpertCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect)
            .ProducesProblem(422);
        reads
            .MapGet(
                "/matches",
                (
                    string organizationSlug,
                    string technologies,
                    string? deploymentContext,
                    string? preferredProvider,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) =>
                    service.MatchCandidatesAsync(
                        new(ParseTechnologies(technologies), deploymentContext, preferredProvider),
                        cancellationToken
                    )
            )
            .WithName("MatchExpertCandidates")
            .ProducesProblem(422);
        reads
            .MapGet(
                "/technology-suggestions",
                (
                    string organizationSlug,
                    string technologies,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) =>
                    service.SuggestTechnologiesAsync(
                        ParseTechnologies(technologies),
                        cancellationToken
                    )
            )
            .WithName("SuggestExpertTechnologies")
            .ProducesProblem(422);

        reads
            .MapGet(
                "/schedule-context",
                (
                    string organizationSlug,
                    [FromQuery] Guid[] personIds,
                    DateOnly startsOn,
                    DateOnly endsOn,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.GetScheduleContextAsync(personIds, startsOn, endsOn, cancellationToken)
            )
            .WithName("GetExpertScheduleContext")
            .ProducesProblem(422);

        reads
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.ListAsync(cancellationToken)
            )
            .WithName("ListExpertRequests")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        reads
            .MapGet(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.GetRequestAsync(id, cancellationToken)
            )
            .WithName("GetExpertRequest")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        reads
            .MapGet(
                "/invitations/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    IExpertInvitations service,
                    CancellationToken cancellationToken
                ) => service.GetInvitationAsync(id, cancellationToken)
            )
            .WithName("GetExpertInvitation")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var changes = writes.MapGroup("/expert-requests").ProducesProblem(409);
        changes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    SendExpertRequest request,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.SendAsync(request, cancellationToken)
            )
            .ProducesProblem(429)
            .WithName("SendExpertRequest");
        changes
            .MapPost(
                "/{id:guid}/cancel",
                (
                    string organizationSlug,
                    Guid id,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.CancelAsync(id, cancellationToken)
            )
            .WithName("CancelExpertRequest");
        changes
            .MapPost(
                "/{id:guid}/invitations/{invitationId:guid}/assignment",
                (
                    string organizationSlug,
                    Guid id,
                    Guid invitationId,
                    AssignExpertToProject request,
                    IExpertRequests service,
                    CancellationToken cancellationToken
                ) => service.AssignAsync(id, invitationId, request, cancellationToken)
            )
            .WithName("AssignExpertToProject");
        changes
            .MapPost(
                "/invitations/{id:guid}/answer",
                (
                    string organizationSlug,
                    Guid id,
                    AnswerExpertInvitation request,
                    IExpertInvitations service,
                    CancellationToken cancellationToken
                ) => service.AnswerAsync(id, request, cancellationToken)
            )
            .WithName("AnswerExpertInvitation");
    }

    private static string[] ParseTechnologies(string technologies) =>
        technologies.Split(
            ',',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries
        );
}
