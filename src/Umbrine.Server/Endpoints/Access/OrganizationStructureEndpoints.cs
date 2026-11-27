using Umbrine.Access.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Access;

internal static class OrganizationStructureEndpoints
{
    internal static void Map(RouteGroupBuilder organization)
    {
        var structure = organization.MapGroup("/structure").ProducesProblem(403);
        structure
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IOrganizationStructure service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetOrganizationStructure")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        var writes = structure
            .MapGroup("/definitions")
            .AddEndpointFilter<ValidateAntiforgery>()
            .ProducesProblem(400)
            .ProducesProblem(409)
            .ProducesProblem(422);
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    CreateStructureDefinition request,
                    IOrganizationStructure service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(request, cancellationToken)
            )
            .WithName("CreateOrganizationStructureDefinition")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPut(
                "/{id:guid}",
                (
                    string organizationSlug,
                    Guid id,
                    ReviseStructureDefinition request,
                    IOrganizationStructure service,
                    CancellationToken cancellationToken
                ) => service.ReviseAsync(id, request, cancellationToken)
            )
            .WithName("ReviseOrganizationStructureDefinition")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        writes
            .MapPost(
                "/{id:guid}/archive",
                (
                    string organizationSlug,
                    Guid id,
                    ArchiveStructureDefinition request,
                    IOrganizationStructure service,
                    CancellationToken cancellationToken
                ) => service.ArchiveAsync(id, request, cancellationToken)
            )
            .WithName("ArchiveOrganizationStructureDefinition")
            .Produces(StatusCodes.Status307TemporaryRedirect);

        OrganizationUnitLeadEndpoints.Map(structure, writes);
        BaselineImportEndpoints.MapStructure(structure);
    }
}
