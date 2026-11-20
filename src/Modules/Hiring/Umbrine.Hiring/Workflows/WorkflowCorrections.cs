using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Workflows;

/// <summary>Compares the published assessment revisions used in decisions with their latest versions.</summary>
internal sealed class WorkflowCorrections(HiringDbContext db)
{
    internal async Task<PendingWorkflowCorrection?> FindAsync(
        HiringPipelineCase pipeline,
        CancellationToken cancellationToken
    )
    {
        var decisions = pipeline
            .Decisions.Where(row =>
                row.Action == HiringPipelineAction.Advance && row.EvidenceIds.Length > 0
            )
            .OrderBy(row => row.Version)
            .ToArray();
        if (decisions.Length == 0)
            return null;

        var observedIds = decisions.SelectMany(row => row.EvidenceIds).Distinct().ToArray();
        var prior = db.InterviewReportCompletions.AsNoTracking().IgnoreAutoIncludes();
        var observed = prior.Where(row => observedIds.Contains(row.Id));
        var reports = await (
            from original in observed
            from revision in prior
            where original.ReportId == revision.ReportId && revision.Revision > original.Revision
            select new
            {
                Original = original.Id,
                revision.Id,
                revision.Revision,
            }
        ).ToArrayAsync(cancellationToken);
        if (reports.Length == 0)
            return null;

        foreach (var decision in decisions)
        {
            var revisions = reports
                .Where(row => decision.EvidenceIds.Contains(row.Original))
                .GroupBy(row => row.Original)
                .Select(group => group.MaxBy(row => row.Revision)!.Id)
                .Order()
                .ToArray();
            if (revisions.Length == 0)
                continue;

            var key = Convert.ToHexStringLower(
                SHA256.HashData(
                    Encoding.UTF8.GetBytes($"{decision.Version}/{string.Join(',', revisions)}")
                )
            );
            if (
                pipeline.Decisions.Any(row =>
                    (
                        row.Action
                        is HiringPipelineAction.KeepPriorDecision
                            or HiringPipelineAction.DeclineAfterCorrection
                    )
                    && row.EvidenceVersion == key
                )
            )
                continue;

            var approvers = pipeline
                .Decisions.Where(row =>
                    row.StagePosition == decision.StagePosition
                    && row.Version < decision.Version
                    && row.Action == HiringPipelineAction.Approve
                    && row.EvidenceVersion == decision.EvidenceVersion
                )
                .Select(row => row.ActorId)
                .Distinct()
                .ToArray();
            return new(key, revisions, approvers.Length == 0 ? [decision.ActorId] : approvers);
        }

        return null;
    }
}

internal sealed record PendingWorkflowCorrection(
    string EvidenceVersion,
    Guid[] Publications,
    Guid[] Reviewers
);
