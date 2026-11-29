using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewPublishedReports(
    HiringDbContext db,
    InterviewSessionAccess access,
    IInterviewSessions sessions,
    IOrganizationMemberDirectory members,
    WorkflowReportVisibility workflowVisibility
) : IInterviewPublishedReports
{
    public async Task<InterviewPublishedReportPage> ListAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        _ = page.Offset;
        var session = await access.GetAsync(interviewSlug, cancellationToken);
        var availability = await workflowVisibility.ReadPeerAvailabilityAsync(
            session,
            access.CurrentUserId,
            cancellationToken
        );
        var canReadPeers = availability == InterviewPeerReportAvailability.Available;
        var query =
            from completion in db.InterviewReportCompletions.AsNoTracking()
            join report in db.InterviewReports.AsNoTracking()
                on completion.ReportId equals report.Id
            where
                report.SessionId == session.Id
                && (canReadPeers || report.OwnerId == access.CurrentUserId)
            select new { Completion = completion, report.OwnerId };
        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.Completion.CompletedAt)
            .ThenByDescending(row => row.Completion.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(row => new
            {
                row.Completion.Id,
                row.OwnerId,
                row.Completion.Revision,
                row.Completion.CompletedAt,
                row.Completion.OverallRating,
            })
            .ToArrayAsync(cancellationToken);
        var authors = new Dictionary<Guid, string>();
        foreach (var authorId in rows.Select(row => row.OwnerId).Distinct())
        {
            authors[authorId] = await AuthorNameAsync(authorId, cancellationToken);
        }

        return new(
            rows.Select(row => new InterviewPublishedReportSummary(
                    row.Id,
                    row.OwnerId,
                    authors[row.OwnerId],
                    row.Revision,
                    row.CompletedAt,
                    row.OverallRating
                ))
                .ToArray(),
            page.PageIndex,
            page.PageSize,
            count,
            availability
        );
    }

    public async Task<InterviewPublishedReportDetail> GetAsync(
        string interviewSlug,
        Guid completionId,
        CancellationToken cancellationToken
    )
    {
        var session = await access.GetAsync(interviewSlug, cancellationToken);
        var reportId =
            await db
                .InterviewReportCompletions.AsNoTracking()
                .Where(row => row.Id == completionId)
                .Select(row => (Guid?)row.ReportId)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InterviewReportCompletionNotFoundException();
        var authorId =
            await db
                .InterviewReports.AsNoTracking()
                .Where(row => row.Id == reportId && row.SessionId == session.Id)
                .Select(row => (Guid?)row.OwnerId)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new InterviewReportCompletionNotFoundException();
        if (
            authorId != access.CurrentUserId
            && await workflowVisibility.ReadPeerAvailabilityAsync(
                session,
                access.CurrentUserId,
                cancellationToken
            ) != InterviewPeerReportAvailability.Available
        )
            throw new InterviewReportCompletionNotFoundException();

        var completion = await db
            .InterviewReportCompletions.AsNoTracking()
            .IgnoreAutoIncludes()
            .Include(row => row.Findings)
            .AsSplitQuery()
            .SingleAsync(row => row.Id == completionId, cancellationToken);
        var detail = await sessions.GetAsync(interviewSlug, cancellationToken);
        return new(
            completion.Id,
            completion.Revision,
            completion.CompletedAt,
            authorId,
            await AuthorNameAsync(authorId, cancellationToken),
            session.CandidateName,
            session.OpeningName,
            new(
                completion.Summary,
                completion
                    .Findings.OrderBy(row => row.Position)
                    .Select(row => new InterviewReportFinding(
                        row.CriterionSlug,
                        row.LevelKey,
                        row.Evidence,
                        row.Comment,
                        []
                    )
                    {
                        RequirementGap = row.RequirementGap,
                    })
                    .ToArray()
            ),
            completion.OverallRating,
            detail.Criteria
        );
    }

    private async Task<string> AuthorNameAsync(
        Guid authorId,
        CancellationToken cancellationToken
    ) => (await members.FindAsync(authorId, cancellationToken))?.DisplayName ?? authorId.ToString();
}
