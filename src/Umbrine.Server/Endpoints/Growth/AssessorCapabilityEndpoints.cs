using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class AssessorCapabilityEndpoints
{
    internal static void Map(RouteGroupBuilder group)
    {
        group
            .MapGet(
                "",
                (
                    string organizationSlug,
                    IMyAssessorCapabilities service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(cancellationToken)
            )
            .WithName("GetMyAssessorCapabilities");
        group
            .MapGet(
                "/options",
                (
                    string organizationSlug,
                    AssessorCapabilityKind kind,
                    string? search,
                    int? pageIndex,
                    int? pageSize,
                    IMyAssessorCapabilities service,
                    CancellationToken cancellationToken
                ) =>
                    service.OptionsAsync(
                        kind,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListMyAssessorCapabilityOptions");
        group
            .MapGet(
                "/evidence-options",
                (
                    string organizationSlug,
                    string? search,
                    int? pageIndex,
                    int? pageSize,
                    IMyAssessorCapabilities service,
                    CancellationToken cancellationToken
                ) =>
                    service.EvidenceOptionsAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        search,
                        cancellationToken
                    )
            )
            .WithName("ListMyAssessorEvidenceOptions");
        group
            .MapGroup("")
            .AddEndpointFilter<ValidateAntiforgery>()
            .MapPut(
                "",
                (
                    string organizationSlug,
                    SaveAssessorCapabilities request,
                    IMyAssessorCapabilities service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(request, cancellationToken)
            )
            .WithName("SaveMyAssessorCapabilities");
    }
}
