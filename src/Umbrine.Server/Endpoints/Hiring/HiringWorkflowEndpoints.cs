using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class HiringWorkflowEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var templates = organization.MapGroup("/hiring/workflow-templates").WithTags("Hiring");
        templates
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IHiringWorkflowPlans plans,
                    CancellationToken cancellationToken
                ) => plans.ListAsync(cancellationToken)
            )
            .WithName("ListHiringWorkflowTemplates");
        templates
            .MapPost(
                "",
                (
                    string organizationSlug,
                    PublishHiringWorkflowTemplate request,
                    IHiringWorkflowPlans plans,
                    CancellationToken cancellationToken
                ) => plans.PublishAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("PublishHiringWorkflowTemplate");

        var selection = organization
            .MapGroup("/hiring/openings/{openingSlug}/workflow")
            .WithTags("Hiring");
        selection
            .MapGet(
                "",
                async (
                    string organizationSlug,
                    string openingSlug,
                    IHiringWorkflowPlans plans,
                    CancellationToken cancellationToken
                ) => TypedResults.Ok(await plans.GetAsync(openingSlug, cancellationToken))
            )
            .WithName("GetOpeningHiringWorkflow");
        selection
            .MapPut(
                "",
                (
                    string organizationSlug,
                    string openingSlug,
                    AdoptHiringWorkflow request,
                    IHiringWorkflowPlans plans,
                    CancellationToken cancellationToken
                ) => plans.AdoptAsync(openingSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("AdoptOpeningHiringWorkflow");
        selection
            .MapPut(
                "/blueprint",
                (
                    string organizationSlug,
                    string openingSlug,
                    SaveHiringWorkflowBlueprint request,
                    IHiringWorkflowPlans plans,
                    CancellationToken cancellationToken
                ) => plans.SaveBlueprintAsync(openingSlug, request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("SaveHiringWorkflowBlueprint");
    }
}
