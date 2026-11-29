using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Workflows;

internal sealed class WorkflowReportVisibility(HiringDbContext db)
{
    internal async Task<InterviewPeerReportAvailability> ReadPeerAvailabilityAsync(
        InterviewSession session,
        Guid actorId,
        CancellationToken cancellationToken
    )
    {
        if (session.ActivityKey == 0)
            return InterviewPeerReportAvailability.Available;

        var stagePosition = WorkflowInterviewActivity.StageOf(session.ActivityKey);
        var pipeline = await db.Set<HiringPipelineCase>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                row => row.ConsiderationId == session.ConsiderationId,
                cancellationToken
            );
        if (pipeline is null)
            return InterviewPeerReportAvailability.OwnReportsOnly;

        var assignments = pipeline
            .Assessments.Where(row => row.StagePosition == stagePosition)
            .ToArray();
        var current = assignments.SingleOrDefault(x => x.SessionId == session.Id);
        if (
            current is null
            || (actorId != pipeline.CoordinatorId && !current.AssessorIds.Contains(actorId))
        )
            return InterviewPeerReportAvailability.OwnReportsOnly;
        if (stagePosition < pipeline.StagePosition)
            return InterviewPeerReportAvailability.Available;

        var template = await db.Set<HiringWorkflowRevision>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleAsync(
                row => row.TemplateId == pipeline.TemplateId && row.Revision == pipeline.Revision,
                cancellationToken
            );
        if (
            assignments.Length
            != template.Stages.Single(stage => stage.Position == stagePosition).Interviews.Count
        )
            return InterviewPeerReportAvailability.AwaitingRequiredAssessments;

        var sessionIds = assignments.Select(row => row.SessionId).ToArray();
        var reports = await (
            from report in db.InterviewReports.AsNoTracking().IgnoreAutoIncludes()
            join publication in db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes()
                on report.Id equals publication.ReportId
            where sessionIds.Contains(report.SessionId)
            select new { report.SessionId, report.OwnerId }
        )
            .Distinct()
            .ToArrayAsync(cancellationToken);
        return assignments.All(assignment =>
            assignment.AssessorIds.All(author =>
                reports.Any(report =>
                    report.SessionId == assignment.SessionId && report.OwnerId == author
                )
            )
        )
            ? InterviewPeerReportAvailability.Available
            : InterviewPeerReportAvailability.AwaitingRequiredAssessments;
    }
}
