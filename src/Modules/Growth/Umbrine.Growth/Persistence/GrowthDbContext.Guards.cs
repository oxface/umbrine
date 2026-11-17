using Gloaming.Agents.EntityFrameworkCore;
using Gloaming.Agents.Workflows.EntityFrameworkCore;
using Gloaming.Auditing.EntityFrameworkCore;
using Gloaming.Conversations.EntityFrameworkCore;
using Gloaming.Persistence.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Experience;
using Umbrine.Growth.Framework;
using Umbrine.Growth.ObjectiveAssistance;
using Umbrine.Growth.ObjectiveReviews;
using Umbrine.Growth.PerformanceReviews;

namespace Umbrine.Growth.Persistence;

public sealed partial class GrowthDbContext
{
    private void ValidateChanges()
    {
        this.ValidateTenantChanges(() => RequiredOrganization);
        if (
            ChangeTracker
                .Entries<ExperiencePolicyRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker
                .Entries<ConfirmedExperienceRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker.Entries<ExperienceRow>().Any(x => x.State == EntityState.Deleted)
        )
            throw new InvalidOperationException(
                "Experience policies and approved results are retained; archive experience records instead of deleting them."
            );
        this.ValidateAuditChanges();
        this.ValidateAgentCheckpointsChanges(RequiredOrganizationKey);
        this.ValidateAgentHistoryChanges(RequiredOrganizationKey);
        this.ValidateConversationTranscriptChanges(RequiredOrganizationKey);
        if (
            ChangeTracker
                .Entries<ObjectiveAssistanceResultRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            throw new InvalidOperationException("Applied Growth assistance results are immutable.");
        if (
            ChangeTracker
                .Entries<ObjectiveReviewRecord>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            throw new InvalidOperationException("Submitted Growth review records are immutable.");
        if (
            ChangeTracker
                .Entries<ReviewCoverageReportRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker
                .Entries<ReviewSourceRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker
                .Entries<ReviewSubmissionRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker
                .Entries<ReviewEventRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
            || ChangeTracker
                .Entries<ReviewLevelOutcomeRow>()
                .Any(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            throw new InvalidOperationException(
                "Submitted performance review records are immutable."
            );
        foreach (
            var entry in ChangeTracker
                .Entries<SkillRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (entry.OriginalValues.GetValue<bool>(nameof(SkillRevisionRow.IsPublished)))
                throw new InvalidOperationException(
                    "Published Growth skill revisions are immutable."
                );
        foreach (
            var entry in ChangeTracker
                .Entries<TargetProfileRevisionRow>()
                .Where(x => x.State is EntityState.Modified or EntityState.Deleted)
        )
            if (entry.OriginalValues.GetValue<bool>(nameof(TargetProfileRevisionRow.IsPublished)))
                throw new InvalidOperationException(
                    "Published Growth profile revisions are immutable."
                );
    }

    private (Guid Id, int Revision)[] ChangedSkillRevisions() =>
        ChangeTracker
            .Entries<SkillLevel>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => (x.Entity.SkillId, x.Entity.Revision))
            .Concat(
                ChangeTracker
                    .Entries<SkillPoint>()
                    .Where(x =>
                        x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted
                    )
                    .Select(x => (x.Entity.SkillId, x.Entity.Revision))
            )
            .Distinct()
            .ToArray();

    private (Guid Id, int Revision)[] ChangedProfileRevisions() =>
        ChangeTracker
            .Entries<TargetProfileRequirement>()
            .Where(x => x.State is EntityState.Added or EntityState.Modified or EntityState.Deleted)
            .Select(x => (x.Entity.ProfileId, x.Entity.Revision))
            .Distinct()
            .ToArray();

    private IQueryable<SkillRevisionRow> PublishedSkillOwners((Guid Id, int Revision)[] changed)
    {
        var ids = changed.Select(x => x.Id).Distinct().ToArray();
        return SkillRevisions
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.IsPublished && ids.Contains(x.SkillId));
    }

    private IQueryable<TargetProfileRevisionRow> PublishedProfileOwners(
        (Guid Id, int Revision)[] changed
    )
    {
        var ids = changed.Select(x => x.Id).Distinct().ToArray();
        return ProfileRevisions
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => x.IsPublished && ids.Contains(x.ProfileId));
    }

    private static void RejectPublishedSkillChanges(
        (Guid Id, int Revision)[] changed,
        SkillRevisionRow[] published
    )
    {
        var keys = published.Select(x => (x.SkillId, x.Number)).ToHashSet();
        if (changed.Any(keys.Contains))
            throw new InvalidOperationException("Published Growth skill rubrics are immutable.");
    }

    private static void RejectPublishedProfileChanges(
        (Guid Id, int Revision)[] changed,
        TargetProfileRevisionRow[] published
    )
    {
        var keys = published.Select(x => (x.ProfileId, x.Number)).ToHashSet();
        if (changed.Any(keys.Contains))
            throw new InvalidOperationException(
                "Published Growth profile requirements are immutable."
            );
    }
}
