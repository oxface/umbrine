using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.AssessmentHistory;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Persistence;

public sealed partial class GrowthDbContext
{
    private Guid[] ChangedHistoricalAssessmentIds() =>
        ChangeTracker
            .Entries()
            .Where(x => x.State is EntityState.Modified or EntityState.Deleted or EntityState.Added)
            .Select(x =>
                x.Entity switch
                {
                    HistoricalAssessment row when x.State != EntityState.Added => row.Id,
                    HistoricalParticipantRow row => row.AssessmentId,
                    HistoricalSkillRow row => row.AssessmentId,
                    HistoricalSkillContributionRow row => row.AssessmentId,
                    HistoricalExperienceRow row => row.AssessmentId,
                    HistoricalConclusionRow row => row.AssessmentId,
                    HistoricalReportedSummaryRow row => row.AssessmentId,
                    _ => Guid.Empty,
                }
            )
            .Where(x => x != Guid.Empty)
            .Distinct()
            .ToArray();

    private IQueryable<Guid> RecordedAssessments(Guid[] ids) =>
        HistoricalAssessments
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => ids.Contains(x.Id) && x.State == HistoricalAssessmentState.Recorded)
            .Select(x => x.Id);

    private void RejectRecordedAssessmentChanges(Guid[] recorded)
    {
        if (recorded.Length == 0)
            return;
        var owners = recorded.ToHashSet();
        foreach (
            var entry in ChangeTracker
                .Entries()
                .Where(x =>
                    x.State is EntityState.Modified or EntityState.Deleted or EntityState.Added
                )
        )
        {
            if (entry.Entity is HistoricalAssessment root && owners.Contains(root.Id))
            {
                if (
                    entry.State != EntityState.Modified
                    || root.State != HistoricalAssessmentState.Draft
                    || entry.Properties.Any(x =>
                        x.IsModified
                        && x.Metadata.Name
                            is not (
                                nameof(HistoricalAssessment.State)
                                or nameof(HistoricalAssessment.Version)
                                or nameof(HistoricalAssessment.RecordedAt)
                            )
                    )
                )
                    throw new InvalidOperationException(
                        "Recorded historical assessment sources are frozen until correction is explicitly opened."
                    );
            }
            else
            {
                var owner = entry.Entity switch
                {
                    HistoricalParticipantRow row => row.AssessmentId,
                    HistoricalSkillRow row => row.AssessmentId,
                    HistoricalSkillContributionRow row => row.AssessmentId,
                    HistoricalExperienceRow row => row.AssessmentId,
                    HistoricalConclusionRow row => row.AssessmentId,
                    HistoricalReportedSummaryRow row => row.AssessmentId,
                    _ => Guid.Empty,
                };
                if (owners.Contains(owner))
                    throw new InvalidOperationException(
                        "Recorded historical assessment source rows are immutable."
                    );
            }
        }
    }
}
