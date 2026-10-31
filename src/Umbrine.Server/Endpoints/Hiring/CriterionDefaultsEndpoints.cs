using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Hiring;

internal static class CriterionDefaultsEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var defaults = organization.MapGroup("/hiring/criterion-defaults").WithTags("Hiring");
        defaults
            .MapGet(
                "",
                (
                    string organizationSlug,
                    ICriterionDefaults service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetCriterionDefaults");
        defaults
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveCriterionScaleDefaults request,
                    ICriterionDefaults service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(409)
            .ProducesProblem(422)
            .WithName("SaveCriterionDefaults");
    }
}
