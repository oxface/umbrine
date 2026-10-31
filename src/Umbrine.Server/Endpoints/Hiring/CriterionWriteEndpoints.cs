using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CriterionWriteEndpoints
{
    internal static void Map(RouteGroupBuilder writes)
    {
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateCriterion");
        writes
            .MapPut(
                "/{criterionSlug}/draft",
                (
                    string organizationSlug,
                    string criterionSlug,
                    SaveCriterionDraft request,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.SaveDraftAsync(criterionSlug, request, cancellationToken)
            )
            .WithName("SaveCriterionDraft");
        writes
            .MapPost(
                "/{criterionSlug}/publish",
                (
                    string organizationSlug,
                    string criterionSlug,
                    CriterionVersion request,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.PublishAsync(criterionSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("PublishCriterion");
        writes
            .MapPost(
                "/{criterionSlug}/revise",
                (
                    string organizationSlug,
                    string criterionSlug,
                    CriterionVersion request,
                    ICriteriaService service,
                    CancellationToken cancellationToken
                ) => service.ReviseAsync(criterionSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("ReviseCriterion");
    }
}
