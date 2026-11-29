using Umbrine.Inference.Allowance;
using Umbrine.Server.Http;
using Umbrine.Server.Inference;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationInferenceAllowanceEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var allowance = organization.MapGroup("/inference-allowance");
        allowance
            .MapGet(
                "",
                (
                    string organizationSlug,
                    CustomerInferenceAllowance service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetCustomerInferenceAllowance")
            .Produces(307);
        allowance
            .MapPut(
                "",
                (
                    string organizationSlug,
                    ChangeOrganizationInferenceSetting request,
                    CustomerInferenceAllowance service,
                    CancellationToken cancellationToken
                ) => service.ChangeAsync(request, cancellationToken)
            )
            .AddEndpointFilter<ValidateAntiforgery>()
            .WithName("ChangeCustomerInferenceSetting")
            .Produces(307)
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
    }
}
