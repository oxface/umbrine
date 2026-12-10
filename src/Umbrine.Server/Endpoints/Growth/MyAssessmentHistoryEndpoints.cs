using Umbrine.Contracts;
using Umbrine.Growth.Contracts;
using Umbrine.Server.Http;

namespace Umbrine.Server.Endpoints.Growth;

internal static class MyAssessmentHistoryEndpoints
{
    internal static void Map(RouteGroupBuilder assessments)
    {
        assessments
            .MapGet(
                "",
                (
                    string organizationSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) =>
                    service.ListAsync(
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("ListMyHistoricalAssessments");
        assessments
            .MapGet(
                "/{assessmentSlug}",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.GetAsync(assessmentSlug, cancellationToken)
            )
            .WithName("GetMyHistoricalAssessment");
        assessments
            .MapGet(
                "/{assessmentSlug}/history",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    int? pageIndex,
                    int? pageSize,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) =>
                    service.HistoryAsync(
                        assessmentSlug,
                        new PageRequest(pageIndex ?? 0, pageSize ?? 25),
                        cancellationToken
                    )
            )
            .WithName("GetMyHistoricalAssessmentHistory");
        assessments
            .MapGet(
                "/{assessmentSlug}/history/{entryId:guid}",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    Guid entryId,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.HistoryEntryAsync(assessmentSlug, entryId, cancellationToken)
            )
            .WithName("GetMyHistoricalAssessmentHistoryEntry");
        var writes = assessments.MapGroup("").AddEndpointFilter<ValidateAntiforgery>();
        writes
            .MapPost(
                "",
                (
                    string organizationSlug,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.CreateAsync(cancellationToken)
            )
            .WithName("CreateMyHistoricalAssessment");
        writes
            .MapPut(
                "/{assessmentSlug}",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    SaveHistoricalAssessment request,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.SaveAsync(assessmentSlug, request, cancellationToken)
            )
            .WithName("SaveMyHistoricalAssessment");
        writes
            .MapPost(
                "/{assessmentSlug}/record",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    GrowthVersion request,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.RecordAsync(assessmentSlug, request.ExpectedVersion, cancellationToken)
            )
            .WithName("RecordMyHistoricalAssessment");
        writes
            .MapPost(
                "/{assessmentSlug}/correct",
                (
                    string organizationSlug,
                    string assessmentSlug,
                    CorrectHistoricalAssessment request,
                    IMyAssessmentHistory service,
                    CancellationToken cancellationToken
                ) => service.CorrectAsync(assessmentSlug, request, cancellationToken)
            )
            .WithName("CorrectMyHistoricalAssessment");
    }
}
