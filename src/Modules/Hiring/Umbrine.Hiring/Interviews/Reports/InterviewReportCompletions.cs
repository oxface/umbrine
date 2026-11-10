using Microsoft.EntityFrameworkCore;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewReportCompletions(
    HiringDbContext db,
    InterviewSessionAccess access,
    IInterviewReportAuthoring authoring,
    CandidateAudit audit,
    TimeProvider clock
) : IInterviewReportCompletions
{
    public async Task<InterviewReportDetail> CompleteAsync(
        string interviewSlug,
        CompleteInterviewReport request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken
            );
            var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            await InterviewReportQueries.LockSourcesAsync(
                db,
                target.SessionId,
                access.CurrentUserId,
                cancellationToken
            );
            target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            if (
                target.Version != request.ExpectedVersion
                || target.SourceVersion != request.ReviewedSourceVersion
            )
                throw new HiringConflictException();
            target.EnsureDraft();
            var report = await GetOwnedReportAsync(target.SessionId, cancellationToken);
            report.Complete(request.ExpectedVersion, target.Detail);
            var completion = InterviewReportCompletion.Capture(
                report,
                target.Detail,
                InterviewReportRules.SelectSources(target.Detail.Sources, target.Detail.Notes),
                clock.GetUtcNow()
            );
            db.InterviewReportCompletions.Add(completion);
            audit.Stage(
                "interview-report",
                report.Id,
                "interview.report-completed",
                new
                {
                    report.Version,
                    completion.Id,
                    completion.Revision,
                    completion.CompletedAt,
                    completion.SourceVersion,
                }
            );
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await authoring.GetTargetAsync(interviewSlug, cancellationToken)).Detail;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error) when (InterviewReportQueries.IsWriteConflict(error))
        {
            throw new HiringConflictException();
        }
    }

    public async Task<InterviewReportDetail> StartRevisionAsync(
        string interviewSlug,
        StartInterviewReportRevision request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.Serializable,
                cancellationToken
            );
            var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            await InterviewReportQueries.LockSourcesAsync(
                db,
                target.SessionId,
                access.CurrentUserId,
                cancellationToken
            );
            target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
            var report = await GetOwnedReportAsync(target.SessionId, cancellationToken);
            report.StartRevision(request.ExpectedVersion);
            audit.Stage(
                "interview-report",
                report.Id,
                "interview.report-revision-started",
                new { report.Version, report.Revision }
            );
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await authoring.GetTargetAsync(interviewSlug, cancellationToken)).Detail;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error) when (InterviewReportQueries.IsWriteConflict(error))
        {
            throw new HiringConflictException();
        }
    }

    public async Task<PagedResult<InterviewReportCompletionSummary>> ListAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        _ = page.Offset;
        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var report = await FindOwnedReportAsync(target.SessionId, cancellationToken);
        if (report is null)
            return new([], page.PageIndex, page.PageSize, 0);
        var query = db
            .InterviewReportCompletions.AsNoTracking()
            .Where(completion => completion.ReportId == report.Id);
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(completion => completion.Revision)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(completion => new InterviewReportCompletionSummary(
                completion.Id,
                completion.Revision,
                completion.CompletedAt
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, count);
    }

    public async Task<InterviewReportCompletionDetail> GetAsync(
        string interviewSlug,
        Guid completionId,
        CancellationToken cancellationToken
    )
    {
        var target = await authoring.GetTargetAsync(interviewSlug, cancellationToken);
        var report = await FindOwnedReportAsync(target.SessionId, cancellationToken);
        if (report is null)
            throw new InterviewReportCompletionNotFoundException();
        var completion =
            await db
                .InterviewReportCompletions.AsNoTracking()
                .AsSplitQuery()
                .SingleOrDefaultAsync(
                    row => row.Id == completionId && row.ReportId == report.Id,
                    cancellationToken
                )
            ?? throw new InterviewReportCompletionNotFoundException();
        return new(
            completion.Id,
            completion.Revision,
            completion.CompletedAt,
            report.OwnerId,
            target.Detail.Interview.CandidateName,
            target.Detail.Interview.OpeningName,
            new(
                completion.Summary,
                completion
                    .Findings.OrderBy(finding => finding.Position)
                    .Select(finding => new InterviewReportFinding(
                        finding.CriterionSlug,
                        finding.LevelKey,
                        finding.Evidence,
                        finding.Comment,
                        finding.SourceKeys
                    )
                    {
                        RequirementGap = finding.RequirementGap,
                    })
                    .ToArray()
            ),
            completion.OverallRating,
            completion.ImpressionComment,
            target.Detail.Interview.Criteria,
            completion
                .Sources.OrderBy(source => source.Position)
                .Select(source => new InterviewReportSource(source.Key, source.Label, source.Text))
                .ToArray(),
            new(completion.OrganizationMethod, completion.PersonalMethod),
            completion.SourceVersion
        );
    }

    private Task<InterviewReport?> FindOwnedReportAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    ) =>
        db
            .InterviewReports.AsNoTracking()
            .SingleOrDefaultAsync(
                report => report.SessionId == sessionId && report.OwnerId == access.CurrentUserId,
                cancellationToken
            );

    private async Task<InterviewReport> GetOwnedReportAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    ) =>
        await db.InterviewReports.SingleOrDefaultAsync(
            report => report.SessionId == sessionId && report.OwnerId == access.CurrentUserId,
            cancellationToken
        ) ?? throw new HiringValidationException("hiring.report.incomplete");
}
