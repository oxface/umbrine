using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<Guid> PrepareAsync(
        SupportingReviewSetup setup,
        CancellationToken cancellationToken
    )
    {
        var (user, name) = await ActorAsync(cancellationToken);
        var person = await GetPreparationSubjectAsync(setup.PersonSlug, user, cancellationToken);

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var lockKey = $"supporting-review:{db.RequiredOrganization:D}:{setup.Id:D}";
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT pg_advisory_xact_lock(hashtextextended({lockKey}, 0))",
            cancellationToken
        );
        var existingPerson = await db
            .PerformanceReviews.Where(x => x.Id == setup.Id)
            .Select(x => (Guid?)x.PersonId)
            .SingleOrDefaultAsync(cancellationToken);
        if (existingPerson is not null)
        {
            if (existingPerson != person.Id)
                throw new GrowthConflictException();

            return setup.Id;
        }

        await LockReviewPersonAsync(person.Id, cancellationToken);
        var row = await CreateReviewHeaderAsync(setup.Id, person, cancellationToken);
        row.EmployeePreparationPrivate = true;
        var profile =
            setup.ProfileSlug is { } slug && setup.ProfileRevision is { } revision
                ? await jobProfiles.GetAsync(slug, revision, cancellationToken)
                : null;
        var skills =
            profile
                ?.Content.Requirements.Select(requirement => new ReviewSkillSelection(
                    requirement.SkillSlug,
                    requirement.Revision,
                    requirement.LevelKey,
                    []
                ))
                .ToArray()
            ?? [];
        var preparation = new ReviewPreparation(
            setup.Title,
            setup.Reason,
            setup.IsPartial,
            setup.DueOn,
            row.CurrentProfile?.Deserialize<JobProfileReference>(),
            profile?.Reference,
            setup.ConsolidatorUserId,
            setup.ApproverUserId,
            [],
            setup.Stages,
            skills
        );

        db.PerformanceReviews.Add(row);
        StageEvent(row, user, name, "review.prepared", "");
        await db.SaveChangesAsync(cancellationToken);
        await SavePreparationCoreAsync(row.Id, new(preparation, row.Version), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return row.Id;
    }

    public async Task<SupportingReviewStatus?> FindStatusAsync(
        Guid id,
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        await ActorAsync(cancellationToken);
        return await db
            .PerformanceReviews.Where(x => x.Id == id && x.PersonId == personId)
            .Select(x => new SupportingReviewStatus(x.State, x.ClosedAt))
            .SingleOrDefaultAsync(cancellationToken);
    }
}
