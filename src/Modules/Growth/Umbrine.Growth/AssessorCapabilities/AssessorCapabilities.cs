using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Growth.Roadmaps;

namespace Umbrine.Growth.AssessorCapabilities;

internal sealed class AssessorCapabilities(
    GrowthDbContext db,
    RoadmapAuthorization authorization,
    GrowthAudit audit,
    AssessorEvidenceSources evidenceSources
) : IMyAssessorCapabilities
{
    public async Task<MyAssessorCapabilities> GetAsync(CancellationToken cancellationToken)
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        var profile = await db
            .AssessorCapabilityProfiles.AsNoTracking()
            .SingleOrDefaultAsync(p => p.PersonId == person.Id, cancellationToken);
        return profile is null
            ? new(0, [], [], [])
            : await DetailsAsync(profile, cancellationToken);
    }

    public async Task<PagedResult<AssessorCapability>> OptionsAsync(
        AssessorCapabilityKind kind,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        await authorization.RequireSelfAsync(cancellationToken);
        var query = Catalogue(kind);
        if (search?.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern =
                "%"
                + search
                    .Trim()
                    .Replace("\\", "\\\\", StringComparison.Ordinal)
                    .Replace("%", "\\%", StringComparison.Ordinal)
                    .Replace("_", "\\_", StringComparison.Ordinal)
                + "%";
            query = query.Where(row =>
                EF.Functions.ILike(row.Name, pattern, "\\")
                || EF.Functions.ILike(row.Group, pattern, "\\")
            );
        }

        var count = await query.CountAsync(cancellationToken);
        var choices = await query
            .OrderBy(x => x.Name)
            .ThenBy(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(choice => new AssessorCapability(choice.Id, choice.Name, choice.Group))
            .ToArrayAsync(cancellationToken);
        return new(choices, page.PageIndex, page.PageSize, count);
    }

    public async Task<PagedResult<AssessorEvidenceChoice>> EvidenceOptionsAsync(
        PageRequest page,
        string? search,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        if (search?.Length > 200)
            throw new GrowthValidationException("collection.search.too-long");

        var options = await evidenceSources.ListAsync(
            person.Id,
            person.UserId!.Value,
            cancellationToken
        );
        var filtered = string.IsNullOrWhiteSpace(search)
            ? options
            : options
                .Where(choice =>
                    choice.Summary.SkillName.Contains(
                        search.Trim(),
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ToArray();
        return new(
            filtered.Skip(page.Offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            filtered.Count
        );
    }

    public async Task<MyAssessorCapabilities> SaveAsync(
        SaveAssessorCapabilities request,
        CancellationToken cancellationToken
    )
    {
        var person = await authorization.RequireSelfAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var profile = await db.AssessorCapabilityProfiles.SingleOrDefaultAsync(
            p => p.PersonId == person.Id,
            cancellationToken
        );
        if (profile is not null)
            await db.Entry(profile).ReloadAsync(cancellationToken);

        var current = profile ?? new AssessorCapabilityProfile(db.RequiredOrganization, person.Id);
        var linked = await ResolveEvidenceAsync(
            current,
            request.Evidence,
            person.Id,
            person.UserId!.Value,
            cancellationToken
        );
        current.Update(request, linked);
        var details = await DetailsAsync(current, cancellationToken);
        if (
            details.Skills.Count != current.Skills.Count
            || details.TaggedAreas.Count != current.TaggedAreas.Count
        )
            throw new GrowthValidationException("growth.assessor-capability.invalid");

        if (profile is null)
            db.AssessorCapabilityProfiles.Add(current);
        audit.Stage(
            "assessor-capabilities",
            current.PersonId,
            current.Version,
            "assessor-capabilities.saved",
            details
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new GrowthConflictException();
        }
        catch (DbUpdateException e)
            when (e.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation
                            or PostgresErrorCodes.ForeignKeyViolation
                    }
            )
        {
            throw new GrowthConflictException();
        }

        return details;
    }

    private async Task<IReadOnlyList<AssessorEvidenceChoice>?> ResolveEvidenceAsync(
        AssessorCapabilityProfile current,
        IReadOnlyList<AssessorEvidenceReference>? requested,
        Guid personId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        if (requested is null)
            return null;
        if (
            requested.Count > 50
            || requested.Distinct().Count() != requested.Count
            || requested.Any(reference =>
                reference is null
                || reference.SourceId == Guid.Empty
                || string.IsNullOrWhiteSpace(reference.SkillSlug)
                || reference.SkillSlug.Length > 100
                || !Enum.IsDefined(reference.Kind)
            )
        )
            throw new GrowthValidationException("growth.assessor-evidence.invalid");

        var retained = current
            .Evidence.Select(evidence => evidence.ToChoice())
            .ToDictionary(choice => choice.Reference);
        var additions = requested.Where(reference => !retained.ContainsKey(reference)).ToArray();
        if (additions.Length > 0)
        {
            var available = (
                await evidenceSources.ListAsync(personId, userId, cancellationToken)
            ).ToDictionary(choice => choice.Reference);
            foreach (var reference in additions)
            {
                if (!available.TryGetValue(reference, out var choice))
                    throw new GrowthValidationException("growth.assessor-evidence.invalid");

                retained.Add(reference, choice);
            }
        }

        return requested.Select(reference => retained[reference]).ToArray();
    }

    private async Task<MyAssessorCapabilities> DetailsAsync(
        AssessorCapabilityProfile profile,
        CancellationToken cancellationToken
    )
    {
        var skillIds = profile.Skills.Select(selection => selection.SkillId).ToArray();
        var tagIds = profile.TaggedAreas.Select(selection => selection.TagId).ToArray();
        var skills = await Catalogue(AssessorCapabilityKind.Skill)
            .Where(choice => skillIds.Contains(choice.Id))
            .OrderBy(choice => choice.Name)
            .ThenBy(choice => choice.Id)
            .Select(choice => new AssessorCapability(choice.Id, choice.Name, choice.Group))
            .ToArrayAsync(cancellationToken);
        var tags = await Catalogue(AssessorCapabilityKind.Tag)
            .Where(choice => tagIds.Contains(choice.Id))
            .OrderBy(choice => choice.Name)
            .ThenBy(choice => choice.Id)
            .Select(choice => new AssessorCapability(choice.Id, choice.Name, choice.Group))
            .ToArrayAsync(cancellationToken);
        return new(
            profile.Version,
            skills,
            tags,
            profile
                .Evidence.OrderBy(evidence => evidence.Position)
                .Select(evidence => evidence.ToChoice())
                .ToArray()
        );
    }

    private IQueryable<CapabilityChoice> Catalogue(AssessorCapabilityKind kind) =>
        kind switch
        {
            AssessorCapabilityKind.Skill => from skill in db.Skills.AsNoTracking()
            join revision in db.SkillRevisions.AsNoTracking()
                on new { SkillId = skill.Id, Number = skill.PublishedNumber } equals new
                {
                    revision.SkillId,
                    Number = (int?)revision.Number,
                }
            where !skill.IsArchived && revision.IsPublished
            select new CapabilityChoice
            {
                Id = skill.Id,
                Name = revision.Name,
                Group = "",
            },
            AssessorCapabilityKind.Tag => db
                .Tags.AsNoTracking()
                .Select(tag => new CapabilityChoice
                {
                    Id = tag.Id,
                    Name = tag.Name,
                    Group = tag.Group,
                }),
            _ => throw new GrowthValidationException("growth.assessor-capability.invalid"),
        };

    private sealed class CapabilityChoice
    {
        public Guid Id { get; init; }
        public string Name { get; init; } = "";
        public string Group { get; init; } = "";
    }
}
