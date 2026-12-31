using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewMethods;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.Contracts.Interviews.Reports;
using Umbrine.Hiring.InterviewMethods;
using Umbrine.Hiring.Interviews.Reports.Authoring;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Interviews.Reports;

internal sealed class InterviewReports(
    HiringDbContext db,
    InterviewSessionAccess access,
    IInterviewSessions sessions,
    CandidateAudit audit
) : IInterviewReports, IInterviewReportAuthoring
{
    public async Task<InterviewReportDetail> GetAsync(
        string interviewSlug,
        CancellationToken cancellationToken
    ) => (await GetTargetAsync(interviewSlug, cancellationToken)).Detail;

    public async Task<InterviewReportTarget> GetTargetAsync(
        string interviewSlug,
        CancellationToken cancellationToken
    )
    {
        var session = await access.GetAsync(interviewSlug, cancellationToken);
        var detail = await sessions.GetAsync(interviewSlug, cancellationToken);
        var notes = await sessions.GetNotesAsync(interviewSlug, cancellationToken);
        var row = await FindReportAsync(session.Id, cancellationToken);
        var methods = await InterviewMethodQueries.GetContextAsync(
            db,
            access.CurrentUserId,
            cancellationToken
        );
        var selection = row is null
            ? new InterviewReportSources(true, notes.Evidence.Select(x => x.Id).ToArray(), "")
            : new(row.IncludeGeneralNotes, row.EvidenceIds, row.TranscriptText);
        var content = row is null
            ? new InterviewReportContent(
                "",
                detail
                    .Criteria.Select(x => new InterviewReportFinding(x.Slug, null, "", "", []))
                    .ToArray()
            )
            : new(
                row.Summary,
                row.Findings.OrderBy(x => x.Position)
                    .Select(x => new InterviewReportFinding(
                        x.CriterionSlug,
                        x.LevelKey,
                        x.Evidence,
                        x.Comment,
                        x.SourceKeys
                    )
                    {
                        RequirementGap = x.RequirementGap,
                    })
                    .ToArray()
            );
        var sourceVersion = Fingerprint(detail, notes, selection, methods);
        return new(
            session,
            new(
                interviewSlug,
                row?.Version ?? 0,
                content,
                row?.ImpressionComment ?? "",
                selection,
                sourceVersion,
                row is not null && row.SourceVersion != sourceVersion,
                detail,
                notes,
                methods,
                row?.OverallRating,
                row?.State ?? InterviewReportState.Draft,
                row?.Revision ?? 1,
                row is null
                    ? null
                    : await db
                        .InterviewReportCompletions.AsNoTracking()
                        .Where(completion => completion.ReportId == row.Id)
                        .OrderByDescending(completion => completion.Revision)
                        .Select(completion => new InterviewReportCompletionSummary(
                            completion.Id,
                            completion.Revision,
                            completion.CompletedAt
                        ))
                        .FirstOrDefaultAsync(cancellationToken)
            )
        );
    }

    public async Task<InterviewReportDetail> SaveAsync(
        string interviewSlug,
        SaveInterviewReport request,
        CancellationToken cancellationToken
    )
    {
        try
        {
            var sessionId = await access.GetIdAsync(interviewSlug, cancellationToken);

            // Lock the sources before reading them. An earlier read would stay in the change tracker and
            // hide a change that commits before the locks. At read committed, a save that waited for the
            // organizer's clock then reads the new state; one older snapshot would refuse it. The report
            // version and the unique index on the author refuse a second save.
            await using var transaction = await db.Database.BeginTransactionAsync(
                System.Data.IsolationLevel.ReadCommitted,
                cancellationToken
            );
            await InterviewReportQueries.LockSourcesAsync(
                db,
                sessionId,
                access.CurrentUserId,
                cancellationToken
            );
            var target = await GetTargetAsync(interviewSlug, cancellationToken);
            if (request.ExpectedSourceVersion != target.SourceVersion)
                throw new HiringConflictException();
            var result = await SaveContentAsync(target, request, null, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (Exception error) when (InterviewReportQueries.IsWriteConflict(error))
        {
            throw new HiringConflictException();
        }
    }

    public async Task<InterviewReportDetail> ApplyProposalAsync(
        InterviewReportTarget target,
        InterviewReportContent proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Report adoption requires a transaction.");
        await access.GetAsync(target.Session.Slug, cancellationToken);
        return await SaveContentAsync(
            target,
            new(
                target.Version,
                target.SourceVersion,
                proposal,
                target.Detail.ImpressionComment,
                target.Detail.Sources,
                target.Detail.OverallRating
            ),
            conversationId,
            cancellationToken
        );
    }

    public async Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string interviewSlug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var target = await GetTargetAsync(interviewSlug, cancellationToken);
        var row = await FindReportAsync(target.SessionId, cancellationToken);
        return row is null
            ? new([], page.PageIndex, page.PageSize, 0)
            : await audit.ReadAsync("interview-report", row.Id, page, cancellationToken);
    }

    private async Task<InterviewReportDetail> SaveContentAsync(
        InterviewReportTarget target,
        SaveInterviewReport request,
        Guid? conversationId,
        CancellationToken cancellationToken
    )
    {
        var row = await db
            .InterviewReports.AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.SessionId == target.SessionId && x.OwnerId == access.CurrentUserId,
                cancellationToken
            );

        // Another save by this author can commit after the target was read. Refuse the older version
        // before its evidence is compared with the newer report.
        if ((row?.Version ?? 0) != request.ExpectedVersion)
            throw new HiringConflictException();

        if (
            request.Sources is null
            || request.Sources.EvidenceIds is null
            || request.Sources.EvidenceIds.Any(id =>
                !target.Detail.Notes.Evidence.Any(x => x.Id == id)
                && row?.EvidenceIds.Contains(id) != true
            )
        )
            throw new HiringValidationException("hiring.report.invalid");
        if (row is null)
        {
            row = InterviewReport.Create(
                db.RequiredOrganization,
                target.SessionId,
                access.CurrentUserId
            );
            db.InterviewReports.Add(row);
        }

        row.UpdateDraft(
            request,
            target.Detail.Interview.Criteria,
            Fingerprint(
                target.Detail.Interview,
                target.Detail.Notes,
                request.Sources,
                target.Detail.Methods
            )
        );
        audit.Stage(
            "interview-report",
            row.Id,
            conversationId is null ? "interview.report-saved" : "interview.report-applied",
            new
            {
                row.Version,
                request.Content,
                request.ImpressionComment,
                request.OverallRating,
                request.Sources,
                row.SourceVersion,
                SourcesSnapshot = InterviewReportRules.SelectSources(
                    request.Sources,
                    target.Detail.Notes
                ),
                Methods = target.Detail.Methods,
                OpeningDescription = target.Detail.Interview.OpeningDescription,
                Rubrics = target.Detail.Interview.Criteria,
                ProposalSource = conversationId,
            }
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception error) when (InterviewReportQueries.IsWriteConflict(error))
        {
            throw new HiringConflictException();
        }

        return (await GetTargetAsync(target.Session.Slug, cancellationToken)).Detail;
    }

    private Task<InterviewReport?> FindReportAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    ) =>
        db
            .InterviewReports.AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.SessionId == sessionId && x.OwnerId == access.CurrentUserId,
                cancellationToken
            );

    private static string Fingerprint(
        InterviewSessionDetail session,
        InterviewNotes notes,
        InterviewReportSources selection,
        InterviewMethodContext methods
    ) =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        session.Criteria,
                        session.OpeningDescription,
                        methods,
                        notes.Version,
                        selection,
                        Sources = InterviewReportRules.SelectSources(selection, notes),
                    }
                )
            )
        );
}
