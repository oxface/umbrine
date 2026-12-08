using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Workflows;

/// <summary>Compares the published assessment revisions used in decisions with their latest versions.</summary>
internal sealed class WorkflowCorrections(HiringDbContext db)
{
    internal IQueryable<Guid> RevisedPublicationIds()
    {
        var reports = db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes();
        return reports
            .Where(original =>
                reports.Any(revision =>
                    revision.OrganizationId == original.OrganizationId
                    && revision.ReportId == original.ReportId
                    && revision.Revision > original.Revision
                )
            )
            .Select(original => original.Id);
    }

    /// <summary>Finds pending corrections assigned to the recipient for the supplied candidates.</summary>
    internal async Task<Dictionary<Guid, PendingWorkflowCorrection>> FindNoticeCasesAsync(
        Guid[] considerationIds,
        Guid recipientId,
        CancellationToken cancellationToken
    )
    {
        if (considerationIds.Length == 0)
            return [];

        var decisions = await db.Set<HiringPipelineDecision>()
            .AsNoTracking()
            .Where(decision => considerationIds.Contains(decision.ConsiderationId))
            .ToArrayAsync(cancellationToken);
        var revisions = await ReadRevisionsAsync(decisions, cancellationToken);
        return decisions
            .GroupBy(decision => decision.ConsiderationId)
            .Select(group => (group.Key, Correction: FindPending(group, revisions)))
            .Where(item => item.Correction?.Reviewers.Contains(recipientId) == true)
            .ToDictionary(item => item.Key, item => item.Correction!);
    }

    internal async Task<PendingWorkflowCorrection?> FindAsync(
        HiringPipelineCase pipeline,
        CancellationToken cancellationToken
    )
    {
        var revisions = await ReadRevisionsAsync(pipeline.Decisions, cancellationToken);
        return FindPending(pipeline.Decisions, revisions);
    }

    private async Task<ReportRevision[]> ReadRevisionsAsync(
        IEnumerable<HiringPipelineDecision> decisions,
        CancellationToken cancellationToken
    )
    {
        var observedIds = decisions
            .Where(row => row.Action == HiringPipelineAction.Advance)
            .SelectMany(row => row.EvidenceIds)
            .Distinct()
            .ToArray();
        if (observedIds.Length == 0)
            return [];

        var reports = db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes();
        return await (
            from original in reports
            where observedIds.Contains(original.Id)
            from revision in reports
            where
                original.OrganizationId == revision.OrganizationId
                && original.ReportId == revision.ReportId
                && revision.Revision > original.Revision
            select new ReportRevision(
                original.Id,
                revision.Id,
                revision.Revision,
                revision.CompletedAt
            )
        ).ToArrayAsync(cancellationToken);
    }

    private static PendingWorkflowCorrection? FindPending(
        IEnumerable<HiringPipelineDecision> history,
        ReportRevision[] reports
    )
    {
        if (reports.Length == 0)
            return null;

        var decisions = history.OrderBy(row => row.Version).ToArray();
        foreach (var decision in decisions.Where(row => row.Action == HiringPipelineAction.Advance))
        {
            var latest = reports
                .Where(row => decision.EvidenceIds.Contains(row.Original))
                .GroupBy(row => row.Original)
                .Select(group => group.MaxBy(row => row.Revision)!)
                .OrderBy(row => row.Id)
                .ToArray();
            if (latest.Length == 0)
                continue;

            var revisions = latest.Select(row => row.Id).ToArray();
            var key = Convert.ToHexStringLower(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes($"{decision.Version}/{string.Join(',', revisions)}")
                )
            );
            if (
                decisions.Any(row =>
                    (
                        row.Action
                        is HiringPipelineAction.KeepPriorDecision
                            or HiringPipelineAction.DeclineAfterCorrection
                    )
                    && row.EvidenceVersion == key
                )
            )
                continue;

            var approvers = decisions
                .Where(row =>
                    row.StagePosition == decision.StagePosition
                    && row.Version < decision.Version
                    && row.Action == HiringPipelineAction.Approve
                    && row.EvidenceVersion == decision.EvidenceVersion
                )
                .Select(row => row.ActorId)
                .Distinct()
                .ToArray();
            return new(
                key,
                revisions,
                approvers.Length == 0 ? [decision.ActorId] : approvers,
                latest.Max(row => row.CompletedAt)
            );
        }

        return null;
    }

    private sealed record ReportRevision(
        Guid Original,
        Guid Id,
        int Revision,
        DateTimeOffset CompletedAt
    );
}

internal sealed record PendingWorkflowCorrection(
    string EvidenceVersion,
    Guid[] Publications,
    Guid[] Reviewers,
    DateTimeOffset CompletedAt
);
