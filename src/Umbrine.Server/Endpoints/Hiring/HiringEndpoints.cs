using Umbrine.Contracts;
using Umbrine.Hiring;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class HiringEndpoints
{
    internal static IServiceCollection AddHiringHttp(
        this IServiceCollection services,
        string connectionString
    )
    {
        services.AddExceptionHandler<HiringExceptionHandler>();
        return services.AddHiringModule(connectionString);
    }

    internal static void Map(RouteGroupBuilder organization)
    {
        CriterionDefaultsEndpoints.Map(organization);
        OpeningTypeEndpoints.Map(organization);
        var criteria = organization
            .MapGroup("/hiring/criteria")
            .WithTags("Hiring")
            .ProducesProblem(404);
        criteria
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    string? search,
                    string? state,
                    string? sort,
                    bool? descending,
                    ICriteriaService service,
                    CancellationToken token
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        state,
                        sort,
                        descending ?? false,
                        token
                    )
            )
            .WithName("ListCriteria");
        criteria
            .MapGet(
                "/{criterionSlug}",
                (
                    string organizationSlug,
                    string criterionSlug,
                    ICriteriaService service,
                    CancellationToken token
                ) => service.GetAsync(criterionSlug, token)
            )
            .WithName("GetCriterion");
        criteria
            .MapGet(
                "/{criterionSlug}/revisions/{number:int}",
                (
                    string organizationSlug,
                    string criterionSlug,
                    int number,
                    ICriteriaService service,
                    CancellationToken token
                ) => service.RevisionAsync(criterionSlug, number, token)
            )
            .WithName("GetCriterionRevision");
        criteria
            .MapGet(
                "/{criterionSlug}/history",
                (
                    string organizationSlug,
                    string criterionSlug,
                    int? pageIndex,
                    int? pageSize,
                    ICriteriaService service,
                    CancellationToken token
                ) =>
                    service.HistoryAsync(
                        criterionSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        token
                    )
            )
            .WithName("GetCriterionHistory");

        var writes = criteria
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "",
                (string organizationSlug, ICriteriaService service, CancellationToken token) =>
                    service.CreateAsync(token)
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
                    CancellationToken token
                ) => service.SaveAsync(criterionSlug, request, token)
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
                    CancellationToken token
                ) => service.PublishAsync(criterionSlug, request.ExpectedVersion, token)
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
                    CancellationToken token
                ) => service.ReviseAsync(criterionSlug, request.ExpectedVersion, token)
            )
            .WithName("ReviseCriterion");
        CriterionConversationEndpoints.Map(criteria, writes);
    }
}
