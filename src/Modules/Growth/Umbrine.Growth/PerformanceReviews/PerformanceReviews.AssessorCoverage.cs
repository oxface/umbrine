using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Growth.AssessorCapabilities;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews
{
    public async Task<ReviewAssessorCoverage> AssessorCoverageAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(id, cancellationToken);
        if (!(await AdmitAsync(row, cancellationToken)).Prepare)
            throw new AccessDeniedException();
        if (row.State != PerformanceReviewState.Draft)
            throw new GrowthConflictException();

        var scope = row.Skills.OrderBy(x => x.Name).ThenBy(x => x.SkillSlug).ToArray();
        var skills = scope.Select(x => new ReviewCapabilitySkill(x.SkillSlug, x.Name)).ToArray();
        if (scope.Length == 0)
            return new(skills, []);

        var scopeIds = scope.Select(x => x.SkillId).ToArray();
        var activeSkillIds = (
            await db
                .Skills.AsNoTracking()
                .Where(skill => scopeIds.Contains(skill.Id) && !skill.IsArchived)
                .Select(skill => skill.Id)
                .ToArrayAsync(cancellationToken)
        ).ToHashSet();
        var tags = (
            await db
                .SkillTags.AsNoTracking()
                .Where(x => scopeIds.Contains(x.SkillId) && db.Tags.Any(tag => tag.Id == x.TagId))
                .ToArrayAsync(cancellationToken)
        ).ToLookup(x => x.SkillId, x => x.TagId);
        var tagIds = tags.SelectMany(x => x).Distinct().ToArray();
        var declarations = await db
            .AssessorCapabilityProfiles.AsNoTracking()
            .Where(x =>
                x.PersonId != row.PersonId
                && (
                    x.Skills.Any(selection => scopeIds.Contains(selection.SkillId))
                    || x.TaggedAreas.Any(selection => tagIds.Contains(selection.TagId))
                )
            )
            .ToArrayAsync(cancellationToken);
        if (declarations.Length == 0)
            return new(skills, []);

        var eligible = (
            await readiness.ListReadyAsync(
                PerformanceReviewPermissions.Contribute,
                cancellationToken
            )
        ).ToHashSet();
        if (eligible.Count == 0)
            return new(skills, []);

        var peopleById = (await people.ListAsync(cancellationToken))
            .Where(person =>
                person.IsAvailable && person.UserId is { } userId && eligible.Contains(userId)
            )
            .ToDictionary(person => person.Id);
        var directory = (await members.ListActiveAsync(cancellationToken)).ToDictionary(x =>
            x.UserId
        );
        var matches = new List<ReviewAssessorMatch>();
        foreach (var declaration in declarations)
        {
            if (
                !peopleById.TryGetValue(declaration.PersonId, out var person)
                || !directory.TryGetValue(person.UserId!.Value, out var member)
            )
                continue;

            var covered = scope
                .Where(skill =>
                    activeSkillIds.Contains(skill.SkillId)
                    && (
                        declaration.Skills.Any(selection => selection.SkillId == skill.SkillId)
                        || tags[skill.SkillId]
                            .Intersect(declaration.TaggedAreas.Select(selection => selection.TagId))
                            .Any()
                    )
                )
                .Select(skill => skill.SkillSlug)
                .ToArray();
            if (covered.Length > 0)
                matches.Add(
                    new(
                        new(member.UserId, member.DisplayName),
                        covered,
                        declaration
                            .Evidence.Where(evidence => covered.Contains(evidence.SkillSlug))
                            .OrderBy(evidence => evidence.Position)
                            .Select(evidence => evidence.ToSummary())
                            .ToArray()
                    )
                );
        }

        return new(
            skills,
            matches
                .OrderByDescending(x => x.SkillSlugs.Count)
                .ThenBy(x => x.Person.Name)
                .ThenBy(x => x.Person.UserId)
                .ToArray()
        );
    }
}
