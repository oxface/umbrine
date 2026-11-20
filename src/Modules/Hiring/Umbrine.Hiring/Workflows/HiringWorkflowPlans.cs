using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewContent;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Workflows;

internal sealed class HiringWorkflowPlans(
    HiringDbContext db,
    OpeningAuthorization authorization,
    IBusinessPermissions permissions,
    IOpeningsService openings,
    OpeningSources sources,
    CandidateAudit audit
) : IHiringWorkflowPlans
{
    public async Task<IReadOnlyList<HiringWorkflowTemplate>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        var revisions = await db.Set<HiringWorkflowRevision>()
            .AsNoTracking()
            .AsSplitQuery()
            .Where(row => !row.IsOpeningPlan)
            .Where(row =>
                !db.Set<HiringWorkflowRevision>()
                    .Any(other =>
                        other.TemplateId == row.TemplateId && other.Revision > row.Revision
                    )
            )
            .OrderBy(row => row.Name)
            .ThenBy(row => row.TemplateId)
            .ToArrayAsync(cancellationToken);
        return revisions.Select(row => row.ToContract()).ToArray();
    }

    public async Task<HiringWorkflowTemplate> PublishAsync(
        PublishHiringWorkflowTemplate request,
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(OpeningPermissions.Maintain, cancellationToken)
            || !await permissions.IsAllowedAsync(HiringPermissions.Maintain, cancellationToken)
        )
            throw new AccessDeniedException();

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var templateId = request.TemplateId ?? Guid.CreateVersion7();
        var latestRevision =
            await db.Set<HiringWorkflowRevision>()
                .Where(row => row.TemplateId == templateId && !row.IsOpeningPlan)
                .MaxAsync(row => (int?)row.Revision, cancellationToken)
            ?? 0;
        if (
            latestRevision != request.ExpectedRevision
            || (request.TemplateId.HasValue && latestRevision == 0)
        )
            throw new HiringConflictException();

        var template = HiringWorkflowRevision.Publish(
            db.RequiredOrganization,
            templateId,
            latestRevision + 1,
            request
        );
        var criterionSlugs = template
            .Stages.SelectMany(stage => stage.Interviews)
            .SelectMany(interview => interview.Sections)
            .SelectMany(section => section.CriterionSlugs)
            .Distinct()
            .ToArray();
        var count = await db.Criteria.CountAsync(
            row => criterionSlugs.Contains(row.Slug),
            cancellationToken
        );
        if (count != criterionSlugs.Length)
            throw new HiringValidationException("hiring.workflow.criteria-invalid");

        db.Add(template);
        var published = template.ToContract();
        audit.Stage("workflow-template", templateId, "workflow-template.published", published);
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return published;
    }

    public async Task<OpeningHiringWorkflow?> GetAsync(
        string openingSlug,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanViewOpeningsAsync(cancellationToken);
        var opening = await openings.GetAsync(openingSlug, cancellationToken);
        var openingId = await OpeningsQueries
            .ForSlug(db, openingSlug)
            .Select(row => row.Id)
            .SingleAsync(cancellationToken);
        var selected = await db.Set<OpeningHiringWorkflowRow>()
            .AsNoTracking()
            .SingleOrDefaultAsync(row => row.OpeningId == openingId, cancellationToken);
        if (selected is null)
            return null;

        var template = await GetRevisionAsync(
            selected.PlanTemplateId ?? selected.TemplateId,
            selected.Revision,
            cancellationToken
        );
        return Resolve(selected, template, opening);
    }

    public async Task<OpeningHiringWorkflow> AdoptAsync(
        string openingSlug,
        AdoptHiringWorkflow request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await OpeningsQueries.LockAsync(db, openingSlug, cancellationToken);
        var opening = await openings.GetAsync(openingSlug, cancellationToken);
        var openingId = await OpeningsQueries
            .ForSlug(db, openingSlug)
            .Select(row => row.Id)
            .SingleAsync(cancellationToken);
        var template = await GetRevisionAsync(
            request.TemplateId,
            request.Revision,
            cancellationToken
        );
        if (template.IsOpeningPlan)
            throw new HiringValidationException("hiring.workflow.revision-unavailable");

        var selected = await db.Set<OpeningHiringWorkflowRow>()
            .SingleOrDefaultAsync(row => row.OpeningId == openingId, cancellationToken);
        if (selected is null)
        {
            selected = OpeningHiringWorkflowRow.Create(db.RequiredOrganization, openingId);
            db.Add(selected);
        }

        if (selected.Version != request.ExpectedVersion)
            throw new HiringConflictException();

        if (selected.TemplateId == template.TemplateId && selected.Revision == template.Revision)
        {
            var current = selected.PlanTemplateId is { } planId
                ? await GetRevisionAsync(planId, selected.Revision, cancellationToken)
                : template;
            return Resolve(selected, current, opening);
        }

        selected.Adopt(template, request.ExpectedVersion);
        var result = Resolve(selected, template, opening);
        audit.Stage(
            "opening",
            openingId,
            "opening.workflow-adopted",
            new
            {
                result.Version,
                template.TemplateId,
                template.Revision,
            }
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<OpeningHiringWorkflow> SaveBlueprintAsync(
        string openingSlug,
        SaveHiringWorkflowBlueprint request,
        CancellationToken cancellationToken
    )
    {
        await authorization.EnsureCanMaintainOpeningsAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await OpeningsQueries.LockAsync(db, openingSlug, cancellationToken);
        var opening = await openings.GetAsync(openingSlug, cancellationToken);
        await sources.LockAsync([opening.Draft], cancellationToken);
        opening = await openings.GetAsync(openingSlug, cancellationToken);
        if (opening.SourceVersion != request.ExpectedOpeningSourceVersion)
            throw new HiringConflictException();

        var openingId = await OpeningsQueries
            .ForSlug(db, openingSlug)
            .Select(row => row.Id)
            .SingleAsync(cancellationToken);
        var selected =
            await db.Set<OpeningHiringWorkflowRow>()
                .SingleOrDefaultAsync(row => row.OpeningId == openingId, cancellationToken)
            ?? throw new HiringValidationException("hiring.workflow.opening-template-required");
        var existing = await GetRevisionAsync(
            selected.PlanTemplateId ?? selected.TemplateId,
            selected.Revision,
            cancellationToken
        );
        var stages = existing.ToContract().Stages.ToArray();
        if (
            request.StagePosition < 0
            || request.StagePosition >= stages.Length
            || request.InterviewPosition < 0
            || request.InterviewPosition >= stages[request.StagePosition].Interviews.Count
        )
            throw new HiringValidationException("hiring.workflow.activity-unavailable");

        OpeningBlueprintRules.Validate(request.Blueprint, "");
        OpeningBlueprintRules.ValidateReferences(request.Blueprint, opening);
        var stage = stages[request.StagePosition];
        var interviews = stage.Interviews.ToArray();
        var currentInterview = interviews[request.InterviewPosition];
        var kit = request.KitQuestions is { } questions
            ? await ResolveKitAsync(questions, request.Blueprint, opening, cancellationToken)
            : currentInterview
                .KitQuestions?.Where(question =>
                    request.Blueprint.Sections.Any(section => section.Key == question.SectionKey)
                )
                .ToArray();
        interviews[request.InterviewPosition] = currentInterview with
        {
            Blueprint = request.Blueprint,
            KitQuestions = kit,
            RequiresLibraryQuestion =
                request.RequiresLibraryQuestion ?? currentInterview.RequiresLibraryQuestion,
            RequiredAssessorCount =
                request.RequiredAssessorCount ?? currentInterview.RequiredAssessorCount,
        };
        stages[request.StagePosition] = stage with { Interviews = interviews };
        var plan = HiringWorkflowRevision.Publish(
            db.RequiredOrganization,
            Guid.CreateVersion7(),
            selected.Revision,
            new(null, 0, existing.Name, stages),
            isOpeningPlan: true
        );
        selected.SavePlan(plan.TemplateId, request.ExpectedVersion);
        db.Add(plan);
        audit.Stage(
            "opening",
            openingId,
            "opening.workflow-blueprint-saved",
            new
            {
                selected.Version,
                selected.TemplateId,
                selected.Revision,
                request.StagePosition,
                request.InterviewPosition,
                request.Blueprint,
            }
        );
        await SaveAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Resolve(selected, plan, opening);
    }

    private async Task<IReadOnlyList<HiringKitQuestion>> ResolveKitAsync(
        IReadOnlyList<HiringKitQuestion> questions,
        OpeningBlueprintContent blueprint,
        OpeningDetail opening,
        CancellationToken cancellationToken
    )
    {
        if (
            questions.Count > 50
            || questions.Any(item => item is null || string.IsNullOrWhiteSpace(item.Slug))
            || questions.DistinctBy(item => (item.SectionKey, item.Slug)).Count() != questions.Count
        )
            throw new HiringValidationException("hiring.workflow.kit-question-unavailable");
        if (questions.Count == 0)
            return [];
        if (
            !await permissions.IsAllowedAsync(InterviewContentPermissions.View, cancellationToken)
            && !await permissions.IsAllowedAsync(
                InterviewContentPermissions.Maintain,
                cancellationToken
            )
        )
            throw new AccessDeniedException();

        var slugs = questions.Select(item => item.Slug).Distinct().ToArray();
        var published = await (
            from item in db.InterviewContent.AsNoTracking()
            join revision in db.InterviewContentRevisions.AsNoTracking()
                on item.Id equals revision.ItemId
            where
                slugs.Contains(item.Slug)
                && !item.IsArchived
                && revision.IsPublished
                && revision.Kind == InterviewContentKind.Question
            select new { item.Slug, Revision = revision }
        )
            .AsSplitQuery()
            .ToArrayAsync(cancellationToken);
        var result = new List<HiringKitQuestion>();
        foreach (var question in questions)
        {
            var section = blueprint.Sections.SingleOrDefault(x => x.Key == question.SectionKey);
            var source = published.SingleOrDefault(row =>
                row.Slug == question.Slug && row.Revision.Number == question.Revision
            );
            if (
                source is null
                || section is null
                || !source.Revision.Criteria.Any(link =>
                    section.CriterionSlugs.Contains(link.CriterionSlug)
                    && opening.Source.Criteria.Any(criterion =>
                        criterion.CriterionSlug == link.CriterionSlug
                        && criterion.Revision == link.CriterionRevision
                    )
                )
            )
                throw new HiringValidationException("hiring.workflow.kit-question-unavailable");
            result.Add(question with { Name = source.Revision.Text.Name });
        }

        return result;
    }

    private async Task<HiringWorkflowRevision> GetRevisionAsync(
        Guid templateId,
        int revision,
        CancellationToken cancellationToken
    ) =>
        await db.Set<HiringWorkflowRevision>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                row => row.TemplateId == templateId && row.Revision == revision,
                cancellationToken
            )
        ?? throw new HiringValidationException("hiring.workflow.revision-unavailable");

    private static OpeningHiringWorkflow Resolve(
        OpeningHiringWorkflowRow selected,
        HiringWorkflowRevision source,
        OpeningDetail opening
    )
    {
        var included = OpeningAssessmentScope
            .IncludedCriteria(opening)
            .ToHashSet(StringComparer.Ordinal);
        var template = source.ToContract();
        var suggested = template
            .Stages.SelectMany(stage => stage.Interviews)
            .SelectMany(interview => interview.Blueprint.Sections)
            .SelectMany(section => section.CriterionSlugs)
            .ToHashSet(StringComparer.Ordinal);
        var stages = template
            .Stages.Select(stage =>
                stage with
                {
                    Interviews = stage
                        .Interviews.Select(interview =>
                            interview with
                            {
                                Blueprint = interview.Blueprint with
                                {
                                    Sections = interview
                                        .Blueprint.Sections.Select(section =>
                                            section with
                                            {
                                                CriterionSlugs = section
                                                    .CriterionSlugs.Where(included.Contains)
                                                    .ToArray(),
                                            }
                                        )
                                        .ToArray(),
                                },
                            }
                        )
                        .ToArray(),
                }
            )
            .ToArray();
        return new(
            selected.Version,
            template with
            {
                Id = selected.TemplateId,
                Stages = stages,
            },
            suggested.Except(included).Order().ToArray(),
            included.Except(suggested).Order().ToArray()
        );
    }

    private async Task SaveAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (DbUpdateException error)
            when (error.GetBaseException()
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new HiringConflictException();
        }
    }
}
