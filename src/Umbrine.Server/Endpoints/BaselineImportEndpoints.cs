using Microsoft.AspNetCore.Mvc;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints;

internal static class BaselineImportEndpoints
{
    // Allow JSON escaping overhead for bounded input. Keep the lower business limit in BaselineCsv.
    private const int MaxRequestBytes = 1024 * 1024;

    internal static void MapPeople(RouteGroupBuilder writes)
    {
        var group = ImportGroup(writes);
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewBaselineImport request,
                    IPersonnelBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(request, cancellationToken)
            )
            .WithName("PreviewPersonnelBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ApplyBaselineImport request,
                    IPersonnelBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyPersonnelBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    internal static void MapEmployment(RouteGroupBuilder writes)
    {
        var group = ImportGroup(writes).MapGroup("/employment");
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewBaselineImport request,
                    IPersonnelEmploymentImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(request, cancellationToken)
            )
            .WithName("PreviewPersonnelEmploymentImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ApplyBaselineImport request,
                    IPersonnelEmploymentImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyPersonnelEmploymentImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    internal static void MapAffiliations(RouteGroupBuilder writes)
    {
        var group = ImportGroup(writes).MapGroup("/affiliations");
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewBaselineImport request,
                    IPersonnelAffiliationImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(request, cancellationToken)
            )
            .WithName("PreviewPersonnelAffiliationsImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ApplyBaselineImport request,
                    IPersonnelAffiliationImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyPersonnelAffiliationsImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    internal static void MapManagers(RouteGroupBuilder writes)
    {
        var group = ImportGroup(writes).MapGroup("/managers");
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewBaselineImport request,
                    IPersonnelManagerImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(request, cancellationToken)
            )
            .WithName("PreviewPersonnelManagersImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ApplyBaselineImport request,
                    IPersonnelManagerImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyPersonnelManagersImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    internal static void MapStructure(RouteGroupBuilder structure)
    {
        var group = ImportGroup(structure).AddEndpointFilter<ValidateAntiforgery>();
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    PreviewBaselineImport request,
                    IOrganizationStructureBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(request, cancellationToken)
            )
            .WithName("PreviewStructureBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ApplyBaselineImport request,
                    IOrganizationStructureBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(request, cancellationToken)
            )
            .WithName("ApplyStructureBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    internal static void MapProjects(RouteGroupBuilder writes)
    {
        var group = ImportGroup(writes).MapGroup("/{dataset}");
        group
            .MapPost(
                "/preview",
                (
                    string organizationSlug,
                    ProjectImportDataset dataset,
                    PreviewBaselineImport request,
                    IProjectBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.PreviewAsync(dataset, request, cancellationToken)
            )
            .WithName("PreviewProjectBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
        group
            .MapPost(
                "/apply",
                (
                    string organizationSlug,
                    ProjectImportDataset dataset,
                    ApplyBaselineImport request,
                    IProjectBaselineImport service,
                    CancellationToken cancellationToken
                ) => service.ApplyAsync(dataset, request, cancellationToken)
            )
            .WithName("ApplyProjectBaselineImport")
            .Produces(StatusCodes.Status307TemporaryRedirect);
    }

    private static RouteGroupBuilder ImportGroup(RouteGroupBuilder parent) =>
        parent
            .MapGroup("/baseline-import")
            .WithMetadata(new RequestSizeLimitAttribute(MaxRequestBytes))
            .ProducesProblem(400)
            .ProducesProblem(403)
            .ProducesProblem(409);
}
