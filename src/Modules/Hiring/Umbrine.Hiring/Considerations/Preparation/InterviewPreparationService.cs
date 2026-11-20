using System.Data;
using System.Security.Cryptography;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Preparation.Authoring;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Considerations.Briefs;
using Umbrine.Hiring.Contracts.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Interviewers;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Hiring.Considerations.Preparation;

internal sealed class InterviewPreparationService(
    HiringDbContext db,
    IConsiderationsService considerations,
    IOpeningBlueprintService blueprints,
    IInterviewersService interviewers,
    IPersonnelDirectory people,
    CandidateAuthorization authorization,
    InterviewContentAuthorization contentAuthorization,
    CandidateAudit audit,
    ICandidateBriefService briefs,
    WorkflowInterviewActivity activities
) : IInterviewPreparationService, IInterviewPreparationAuthoring
{
    public async Task<InterviewPreparationDetail> GetAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    ) => ToDetail(await ReadTargetAsync(considerationSlug, activityKey, cancellationToken));

    public async Task<PagedResult<PreparationMaterial>> ListMaterialsAsync(
        string considerationSlug,
        string sectionKey,
        Guid personId,
        PageRequest page,
        string? search,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        var target = await ReadTargetAsync(considerationSlug, activityKey, cancellationToken);
        var section =
            target.Blueprint.Content.Sections.SingleOrDefault(x => x.Key == sectionKey)
            ?? throw new HiringValidationException("hiring.preparation.invalid");
        var matches = target
            .Materials.Where(x =>
                x.IsLatest
                && InterviewPreparationRules.IsEligible(x, section, personId, target.Pool)
            )
            .Select(x => x.Material)
            .Where(x =>
                string.IsNullOrWhiteSpace(search)
                || (x.Name + " " + x.TechnologyContext).Contains(
                    search.Trim(),
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .OrderBy(x => x.Name, StringComparer.OrdinalIgnoreCase)
            .ThenBy(x => x.Slug, StringComparer.Ordinal)
            .ToArray();
        return new(
            matches.Skip(page.Offset).Take(page.PageSize).ToArray(),
            page.PageIndex,
            page.PageSize,
            matches.Length
        );
    }

    public async Task<InterviewPreparationDetail> SaveAsync(
        string considerationSlug,
        SaveInterviewPreparation request,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        InterviewPreparationRules.Validate(request.Sections);
        try
        {
            // Source reads and the write share a serializable snapshot. Concurrent edits either precede
            // this preparation or invalidate it; they cannot produce an adopted mixture of sources.
            await using var transaction = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );
            var target = await ReadTargetAsync(considerationSlug, activityKey, cancellationToken);
            if (target.Case.IsArchived || target.SourceVersion != request.ExpectedSourceVersion)
                throw new HiringConflictException();
            var result = await SaveContentAsync(target, request, null, cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception exception)
            when (exception
                    is PostgresException { SqlState: PostgresErrorCodes.SerializationFailure }
                || exception
                    is DbUpdateException
                    {
                        InnerException: PostgresException
                        {
                            SqlState: PostgresErrorCodes.SerializationFailure
                                or PostgresErrorCodes.UniqueViolation
                        }
                    }
            )
        {
            throw new HiringConflictException();
        }
    }

    public async Task<InterviewPreparationTarget> GetTargetAsync(
        string considerationSlug,
        CancellationToken cancellationToken,
        int activityKey = 0
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        var target = await ReadTargetAsync(considerationSlug, activityKey, cancellationToken);
        if (target.Case.IsArchived)
            throw new HiringConflictException();
        return target;
    }

    public async Task<InterviewPreparationDetail> ApplyProposalAsync(
        InterviewPreparationTarget target,
        InterviewPreparationProposal proposal,
        Guid conversationId,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainConsiderationsAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            throw new InvalidOperationException("Preparation adoption requires a transaction.");
        return await SaveContentAsync(
            target,
            new(proposal.Sections, target.Version, target.SourceVersion),
            conversationId,
            cancellationToken
        );
    }

    private async Task<InterviewPreparationDetail> SaveContentAsync(
        InterviewPreparationTarget target,
        SaveInterviewPreparation request,
        Guid? conversationId,
        CancellationToken cancellationToken
    )
    {
        ValidateReferences(request, target);
        var row =
            target.Preparation
            ?? InterviewPreparation.Create(
                db.RequiredOrganization,
                target.ConsiderationId,
                target.ActivityKey
            );
        if (target.Preparation is null)
            db.InterviewPreparations.Add(row);
        row.Save(request, target.Blueprint.Content);
        var result = ToDetail(target with { Preparation = row });
        audit.Stage(
            "consideration",
            target.ConsiderationId,
            "consideration.interview-prepared",
            new
            {
                target.ActivityKey,
                Preparation = new
                {
                    result.Name,
                    result.TotalMinutes,
                    result.Sections,
                    result.SelectedMaterials,
                    Participants = target
                        .Pool.Members.Where(member =>
                            result.Sections.Any(section =>
                                section.Selection.ParticipantIds.Contains(member.PersonId)
                            )
                        )
                        .Select(member => new
                        {
                            member.PersonId,
                            member.PersonSlug,
                            member.DisplayName,
                        })
                        .ToArray(),
                },
                result.Version,
                result.SourceVersion,
                ProposalSource = conversationId,
            }
        );
        await db.SaveChangesAsync(cancellationToken);
        return result;
    }

    private static void ValidateReferences(
        SaveInterviewPreparation request,
        InterviewPreparationTarget target
    )
    {
        if (
            !request
                .Sections.Select(x => x.SectionKey)
                .SequenceEqual(target.Blueprint.Content.Sections.Select(x => x.Key))
        )
            throw new HiringValidationException("hiring.preparation.invalid");
        foreach (var selection in request.Sections)
        {
            var section = target.Blueprint.Content.Sections.Single(x =>
                x.Key == selection.SectionKey
            );
            var previous = target.Preparation?.Sections.SingleOrDefault(x => x.Key == section.Key);
            if (
                selection.ParticipantIds.Any(id =>
                    !target.Pool.Members.Any(x => x.PersonId == id && x.IsActive)
                    && !(previous?.ParticipantIds.Contains(id) ?? false)
                )
            )
                throw new HiringValidationException("hiring.preparation.participant-unavailable");
            foreach (var item in selection.Materials)
            {
                var material = target.Materials.SingleOrDefault(x =>
                    x.Material.Slug == item.Slug && x.Material.Revision == item.Revision
                );
                if (material is not null)
                    InterviewPreparationRules.ValidateUsage(item, material.Material);
                if (
                    material is not null
                    && InterviewPreparationRules.IsEligible(
                        material,
                        section,
                        item.PersonId,
                        target.Pool
                    )
                )
                    continue;
                // Existing material stays inspectable/removable when a source becomes unavailable;
                // it must not be reassigned or introduced into a different section through this path.
                if (
                    !(
                        previous?.Materials.Any(x =>
                            x.Slug == item.Slug
                            && x.Revision == item.Revision
                            && x.PersonId == item.PersonId
                        ) ?? false
                    )
                )
                    throw new HiringValidationException("hiring.preparation.material-unavailable");
            }
        }
    }

    private async Task<InterviewPreparationTarget> ReadTargetAsync(
        string slug,
        int activityKey,
        CancellationToken cancellationToken
    )
    {
        // Authorize the private case before looking up any of its sources or preparation.
        var record = await considerations.GetAsync(slug, cancellationToken);
        await contentAuthorization.EnsureCanViewContentAsync(cancellationToken);
        var id = await db
            .Considerations.Where(x => x.Slug == slug)
            .Select(x => x.Id)
            .SingleAsync(cancellationToken);
        var (blueprint, requiresLibraryQuestion, kitQuestions) =
            activityKey == 0
                ? (await blueprints.GetAsync(record.Opening.Slug, cancellationToken), false, [])
                : await activities.ResolveAsync(record, id, activityKey, cancellationToken);
        var pool = await interviewers.GetPoolAsync(record.Opening.Slug, cancellationToken);
        var preparation = await db
            .InterviewPreparations.AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.ConsiderationId == id && x.ActivityKey == activityKey,
                cancellationToken
            );
        var selectedSlugs = (
            preparation?.Sections.SelectMany(x => x.Materials).Select(x => x.Slug) ?? []
        )
            .Concat(kitQuestions.Select(question => question.Slug))
            .Distinct()
            .ToArray();
        var criterionSlugs = blueprint
            .Content.Sections.SelectMany(x => x.CriterionSlugs)
            .Distinct()
            .ToArray();
        var rows = await (
            from item in db.InterviewContent.AsNoTracking()
            join revision in db.InterviewContentRevisions.AsNoTracking()
                on item.Id equals revision.ItemId
            where
                revision.IsPublished
                && (
                    selectedSlugs.Contains(item.Slug)
                    || revision.Criteria.Any(x => criterionSlugs.Contains(x.CriterionSlug))
                )
            orderby item.Slug, revision.Number
            select new { Item = item, Revision = revision }
        )
            .AsSplitQuery()
            .ToArrayAsync(cancellationToken);
        var directory = (await people.ListAsync(cancellationToken))
            .Where(x => x.UserId != null)
            .ToArray();
        var userIds = directory
            .Where(x => pool.Members.Any(m => m.PersonId == x.Id))
            .Select(x => x.UserId!.Value)
            .Distinct()
            .ToArray();
        var exclusions = await db
            .InterviewContentExclusions.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(x => userIds.Contains(x.OwnerId))
            .Select(x => new { x.OwnerId, x.ItemId })
            .ToArrayAsync(cancellationToken);
        var material = rows.Select(x => new PreparationMaterialSource(
                new(
                    x.Item.Slug,
                    x.Revision.Number,
                    x.Revision.Kind,
                    x.Revision.Text.Name,
                    x.Revision.Text.EstimatedMinutes,
                    x.Revision.Text.TechnologyContext,
                    x.Revision.Criteria.Select(c => c.CriterionSlug).ToArray()
                ),
                x.Revision.Criteria.ToDictionary(c => c.CriterionSlug, c => c.CriterionRevision),
                !x.Item.IsArchived,
                x.Item.PublishedNumber == x.Revision.Number,
                directory
                    .Where(p => exclusions.Any(e => e.OwnerId == p.UserId && e.ItemId == x.Item.Id))
                    .Select(p => p.Id)
                    .ToHashSet()
            )
            {
                Content = x.Revision.ToDraft(),
            })
            .ToArray();
        var sourceVersion = Convert.ToHexStringLower(
            SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(
                    new
                    {
                        CaseVersion = record.Version,
                        record.CandidateVersion,
                        Blueprint = blueprint,
                        Pool = pool,
                        Materials = material
                            .Where(x => x.CriterionRevisions.Keys.Any(criterionSlugs.Contains))
                            .Select(x => new
                            {
                                x.Material,
                                x.CriterionRevisions,
                                x.IsActive,
                                x.IsLatest,
                                Exclusions = x.ExcludedPersonIds.Order().ToArray(),
                            }),
                    }
                )
            )
        );
        var brief = await briefs.GetAsync(slug, cancellationToken);
        return new(
            record,
            id,
            activityKey,
            preparation,
            blueprint,
            pool,
            material,
            sourceVersion,
            brief.Content,
            brief.IsSourceChanged,
            requiresLibraryQuestion
        )
        {
            KitQuestions = kitQuestions,
        };
    }

    private static PreparationMaterialSource? FindEligibleMaterial(
        InterviewPreparationTarget target,
        OpeningBlueprintSection section,
        PreparedMaterial selected
    ) =>
        target.Materials.SingleOrDefault(source =>
            source.Material.Slug == selected.Slug
            && source.Material.Revision == selected.Revision
            && InterviewPreparationRules.IsEligible(source, section, selected.PersonId, target.Pool)
        );

    internal static InterviewPreparationDetail ToDetail(InterviewPreparationTarget target)
    {
        var sections = target.Preparation is { } preparation
            ? preparation
                .Sections.OrderBy(x => x.Position)
                .Select(x => new PreparedInterviewSection(
                    new(
                        x.Key,
                        x.Title,
                        x.Objective,
                        x.Responsibility,
                        x.Minutes,
                        x.CriterionSlugs.ToArray()
                    ),
                    new(
                        x.Key,
                        x.ParticipantIds.ToArray(),
                        x.Materials.OrderBy(m => m.Position)
                            .Select(m => new PreparedMaterial(m.Slug, m.Revision, m.PersonId)
                            {
                                IsBackup = m.IsBackup,
                                Rationale = m.Rationale,
                                DiscussionGuide = m.DiscussionGuide,
                                PlannedMinutes = m.PlannedMinutes,
                            })
                            .ToArray()
                    )
                    {
                        DeliveryNotes = x.DeliveryNotes,
                    }
                ))
                .ToArray()
            : target
                .Blueprint.Content.Sections.Select(x => new PreparedInterviewSection(
                    x,
                    new(x.Key, [], [])
                ))
                .ToArray();
        var selected = sections
            .SelectMany(x => x.Selection.Materials)
            .Select(x => (x.Slug, x.Revision))
            .ToHashSet();
        var activityMaterials =
            target.ActivityKey == 0
                ? []
                : sections
                    .SelectMany(section =>
                        section.Selection.Materials.Select(material => new
                        {
                            material.IsBackup,
                            Source = FindEligibleMaterial(target, section.Section, material),
                        })
                    )
                    .ToArray();
        return new(
            target.Case.Slug,
            target.Preparation?.Version ?? 0,
            target.SourceVersion,
            target.Preparation is not null
                && target.Preparation.SourceVersion != target.SourceVersion,
            target.Preparation?.Name ?? target.Blueprint.Content.Name,
            target.Preparation?.TotalMinutes ?? target.Blueprint.Content.TotalMinutes,
            sections,
            target
                .Materials.Where(x => selected.Contains((x.Material.Slug, x.Material.Revision)))
                .Select(x => x.Material)
                .ToArray(),
            InterviewPreparationRules.Analyze(sections, target.Pool, target.Materials),
            target.Blueprint,
            target.Pool,
            target.ActivityKey,
            target.RequiresLibraryQuestion
                && !activityMaterials.Any(material =>
                    !material.IsBackup
                    && material.Source?.Material.Kind == InterviewContentKind.Question
                ),
            activityMaterials.Any(material => material.Source is null)
        )
        {
            KitQuestions = target
                .KitQuestions.Select(question =>
                {
                    var section = target.Blueprint.Content.Sections.SingleOrDefault(x =>
                        x.Key == question.SectionKey
                    );
                    var source = target.Materials.SingleOrDefault(x =>
                        x.Material.Slug == question.Slug
                        && x.Material.Revision == question.Revision
                        && x.IsActive
                    );
                    return new InterviewPreparationKitQuestion(
                        question.SectionKey,
                        question.Slug,
                        question.Revision,
                        question.Name,
                        source?.Material,
                        section is null || source is null
                            ? []
                            : target
                                .Pool.Members.Where(person =>
                                    InterviewPreparationRules.IsEligible(
                                        source,
                                        section,
                                        person.PersonId,
                                        target.Pool
                                    )
                                )
                                .Select(person => person.PersonId)
                                .ToArray()
                    );
                })
                .ToArray(),
        };
    }
}
