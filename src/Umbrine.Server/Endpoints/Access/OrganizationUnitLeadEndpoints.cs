using Umbrine.Access.Contracts;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationUnitLeadEndpoints
{
    internal static void Map(RouteGroupBuilder structure, RouteGroupBuilder writes)
    {
        structure
            .MapGet(
                "/unit-lead-candidates",
                (
                    string organizationSlug,
                    IOrganizationUnitLeads leads,
                    CancellationToken cancellationToken
                ) => leads.ListCandidatesAsync(cancellationToken)
            )
            .WithName("ListOrganizationUnitLeadCandidates")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var assignments = writes.MapGroup("/{id:guid}/unit-leads");
        assignments
            .MapPost(
                "",
                (
                    string organizationSlug,
                    Guid id,
                    ScheduleUnitLead request,
                    IOrganizationUnitLeads leads,
                    CancellationToken cancellationToken
                ) => leads.ScheduleAsync(id, request, cancellationToken)
            )
            .WithName("ScheduleOrganizationUnitLead")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        assignments
            .MapPost(
                "/{assignmentId:guid}/end",
                (
                    string organizationSlug,
                    Guid id,
                    Guid assignmentId,
                    EndUnitLead request,
                    IOrganizationUnitLeads leads,
                    CancellationToken cancellationToken
                ) => leads.EndAsync(id, assignmentId, request, cancellationToken)
            )
            .WithName("EndOrganizationUnitLead")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        assignments
            .MapPost(
                "/{assignmentId:guid}/cancel",
                (
                    string organizationSlug,
                    Guid id,
                    Guid assignmentId,
                    CancelScheduledUnitLead request,
                    IOrganizationUnitLeads leads,
                    CancellationToken cancellationToken
                ) => leads.CancelAsync(id, assignmentId, request, cancellationToken)
            )
            .WithName("CancelOrganizationUnitLead")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }
}
