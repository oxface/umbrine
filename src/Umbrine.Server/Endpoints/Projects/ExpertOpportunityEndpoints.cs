using Umbrine.Projects.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Projects;

internal static class ExpertOpportunityEndpoints
{
    internal static void MapCoordinator(RouteGroupBuilder writes)
    {
        var opportunities = writes.MapGroup("/expert-requests/opportunities").ProducesProblem(409);
        opportunities
            .MapPost(
                "",
                (
                    string organizationSlug,
                    PublishExpertOpportunity request,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.PublishAsync(request, cancellationToken)
            )
            .WithName("PublishExpertOpportunity");
        opportunities
            .MapPost(
                "/{id:guid}/interest/{interestId:guid}/select",
                (
                    string organizationSlug,
                    Guid id,
                    Guid interestId,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.SelectAsync(id, interestId, cancellationToken)
            )
            .ProducesProblem(429)
            .WithName("SelectExpertInterest");
        opportunities
            .MapPost(
                "/{id:guid}/close",
                (
                    string organizationSlug,
                    Guid id,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.CloseAsync(id, cancellationToken)
            )
            .WithName("CloseExpertOpportunity");
    }

    internal static void MapEmployee(RouteGroupBuilder organization)
    {
        var opportunities = organization.MapGroup("/employee/opportunities").WithTags("Employee");
        opportunities
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.BrowseAsync(cancellationToken)
            )
            .WithName("BrowseEmployeeOpportunities");
        var writes = opportunities
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(404)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "/{id:guid}/interest",
                (
                    string organizationSlug,
                    Guid id,
                    ExpressExpertInterest request,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.ExpressInterestAsync(id, request, cancellationToken)
            )
            .WithName("ExpressExpertInterest");
        writes
            .MapPost(
                "/{id:guid}/withdraw",
                (
                    string organizationSlug,
                    Guid id,
                    IExpertOpportunities service,
                    CancellationToken cancellationToken
                ) => service.WithdrawInterestAsync(id, cancellationToken)
            )
            .WithName("WithdrawExpertInterest");
    }
}
