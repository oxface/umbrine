using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Personnel;

internal static class HireIntakeEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var hires = organization.MapGroup("/personnel/confirmed-hires").WithTags("Personnel");
        var writes = hires.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();

        hires
            .MapGet(
                "",
                (
                    string organizationSlug,
                    [AsParameters] PageRequest page,
                    IHiringEmploymentHandoffs handoffs,
                    CancellationToken cancellationToken
                ) => handoffs.ListAsync(page, cancellationToken)
            )
            .WithName("ListPersonnelConfirmedHires");
        hires
            .MapGet(
                "/{considerationSlug}",
                async (
                    string organizationSlug,
                    string considerationSlug,
                    IHiringEmploymentHandoffs handoffs,
                    CancellationToken cancellationToken
                ) => TypedResults.Ok(await handoffs.GetAsync(considerationSlug, cancellationToken))
            )
            .WithName("GetPersonnelConfirmedHire");
        writes
            .MapPost(
                "/{considerationSlug}",
                (
                    string organizationSlug,
                    string considerationSlug,
                    ApplyHireEmploymentHandoff request,
                    IHiringEmploymentHandoffs handoffs,
                    CancellationToken cancellationToken
                ) => handoffs.ApplyAsync(considerationSlug, request, cancellationToken)
            )
            .WithName("RecordPersonnelConfirmedHire");
    }
}
