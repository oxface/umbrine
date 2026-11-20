using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Hiring.Contracts.Considerations;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Interviews;
using Umbrine.Hiring.Openings;
using Umbrine.Hiring.Openings.Blueprints;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Workflows;

/// <summary>Resolves an interview in the candidate's adopted and currently active workflow stage.</summary>
internal sealed class WorkflowInterviewActivity(
    HiringDbContext db,
    IOpeningsService openings,
    IOrganizationMemberDirectory members
)
{
    internal const int MaximumInterviewsPerStage = 10;

    internal static int Key(int stagePosition, int interviewPosition) =>
        stagePosition * MaximumInterviewsPerStage + interviewPosition + 1;

    internal static int StageOf(int key) => (key - 1) / MaximumInterviewsPerStage;

    internal async Task<(
        OpeningBlueprintDetail Blueprint,
        bool RequiresLibraryQuestion,
        IReadOnlyList<HiringKitQuestion> KitQuestions
    )> ResolveAsync(
        ConsiderationDetail consideration,
        Guid considerationId,
        int key,
        CancellationToken cancellationToken
    )
    {
        if (key <= 0)
            throw new HiringValidationException("hiring.workflow.activity-unavailable");

        var stagePosition = StageOf(key);
        var interviewPosition = (key - 1) % MaximumInterviewsPerStage;
        var pipeline = await db.Set<HiringPipelineCase>()
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(row => row.ConsiderationId == considerationId)
            .Select(row => new
            {
                row.TemplateId,
                row.Revision,
                row.StagePosition,
                row.State,
            })
            .SingleOrDefaultAsync(cancellationToken);
        if (
            pipeline is null
            || stagePosition != pipeline.StagePosition
            || pipeline.State is not Umbrine.Hiring.Contracts.Workflows.HiringPipelineState.Active
        )
            throw new HiringValidationException("hiring.workflow.activity-unavailable");

        var template = await db.Set<HiringWorkflowRevision>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleAsync(
                row => row.TemplateId == pipeline.TemplateId && row.Revision == pipeline.Revision,
                cancellationToken
            );
        var stage = template.Stages.Single(row => row.Position == stagePosition);
        var interview =
            stage.Interviews.SingleOrDefault(row => row.Position == interviewPosition)
            ?? throw new HiringValidationException("hiring.workflow.activity-unavailable");
        var opening = await openings.GetAsync(consideration.Opening.Slug, cancellationToken);
        var included = OpeningAssessmentScope
            .IncludedCriteria(opening)
            .ToHashSet(StringComparer.Ordinal);
        var activity = interview.ToContract();
        var blueprint = activity.Blueprint;
        blueprint = blueprint with
        {
            Sections = blueprint
                .Sections.Select(section =>
                    section with
                    {
                        CriterionSlugs = section.CriterionSlugs.Where(included.Contains).ToArray(),
                    }
                )
                .ToArray(),
        };
        return (
            new(
                opening.Slug,
                template.Revision,
                blueprint,
                "",
                $"{template.TemplateId:N}-{template.Revision}-{key}",
                false,
                OpeningBlueprintRules.Analyze(blueprint, opening),
                opening
            ),
            interview.RequiresLibraryQuestion,
            activity.KitQuestions ?? []
        );
    }

    /// <summary>Loads the active, coordinator-owned slot for a workflow session in the caller's transaction.</summary>
    internal async Task<(HiringPipelineCase Pipeline, int Position, int Minimum)> GetStartSlotAsync(
        Guid considerationId,
        int key,
        Guid actor,
        CancellationToken cancellationToken
    )
    {
        var pipeline =
            await db.Set<HiringPipelineCase>()
                .AsSplitQuery()
                .SingleOrDefaultAsync(
                    row => row.ConsiderationId == considerationId,
                    cancellationToken
                )
            ?? throw new HiringValidationException("hiring.workflow.activity-unavailable");
        if (pipeline.CoordinatorId != actor)
            throw new AccessDeniedException();

        var stage = StageOf(key);
        if (pipeline.StagePosition != stage || pipeline.State != HiringPipelineState.Active)
            throw new HiringValidationException("hiring.workflow.activity-unavailable");

        var position = (key - 1) % MaximumInterviewsPerStage;
        var minimum =
            await db.Set<HiringWorkflowInterviewRow>()
                .AsNoTracking()
                .IgnoreAutoIncludes()
                .Where(row =>
                    row.TemplateId == pipeline.TemplateId
                    && row.Revision == pipeline.Revision
                    && row.StagePosition == stage
                    && row.Position == position
                )
                .Select(row => (int?)row.RequiredAssessorCount)
                .SingleOrDefaultAsync(cancellationToken)
            ?? throw new HiringValidationException("hiring.workflow.activity-unavailable");
        return (pipeline, position, minimum);
    }

    internal async Task<Guid[]> ResolveAssessorsAsync(
        IReadOnlySet<Guid> preparedPeople,
        IReadOnlyDictionary<Guid, Guid> linkedAccounts,
        int minimum,
        CancellationToken cancellationToken
    )
    {
        var active = (await members.ListActiveAsync(cancellationToken))
            .Select(member => member.UserId)
            .ToHashSet();
        var accounts = preparedPeople
            .Where(person =>
                linkedAccounts.TryGetValue(person, out var account) && active.Contains(account)
            )
            .Select(person => linkedAccounts[person])
            .Distinct()
            .ToArray();
        if (
            preparedPeople.Count != accounts.Length
            || accounts.Length < minimum
            || accounts.Length > 20
        )
            throw new HiringValidationException("hiring.workflow.linked-assessors-required");

        return accounts;
    }

    /// <summary>Reads handoff notes after interview admission, limited to the coordinator or an assessor assigned to this session.</summary>
    internal async Task<IReadOnlyList<HiringStageHandoff>> ReadHandoffsAsync(
        InterviewSession session,
        Guid actor,
        CancellationToken cancellationToken
    )
    {
        if (session.ActivityKey == 0)
            return [];

        var stagePosition = StageOf(session.ActivityKey);
        var pipeline = await db.Set<HiringPipelineCase>()
            .AsNoTracking()
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                row => row.ConsiderationId == session.ConsiderationId,
                cancellationToken
            );
        if (
            pipeline is null
            || (
                pipeline.CoordinatorId != actor
                && !pipeline.Assessments.Any(assignment =>
                    assignment.SessionId == session.Id && assignment.AssessorIds.Contains(actor)
                )
            )
        )
            return [];

        var handoffs = pipeline.PriorHandoffs(stagePosition).ToArray();
        if (handoffs.Length == 0)
            return [];

        var stages = await db.Set<HiringWorkflowStageRow>()
            .AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(stage =>
                stage.TemplateId == pipeline.TemplateId && stage.Revision == pipeline.Revision
            )
            .ToDictionaryAsync(stage => stage.Position, stage => stage.Name, cancellationToken);
        return handoffs
            .Select(decision => decision.ToHandoff(stages[decision.StagePosition]))
            .ToArray();
    }
}
