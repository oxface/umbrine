using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Openings.Blueprints;
using Umbrine.Hiring.Contracts.Workflows;
using Umbrine.Hiring.Openings.Blueprints;

namespace Umbrine.Hiring.Workflows;

internal sealed class HiringWorkflowRevision
{
    public Guid OrganizationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public string Name { get; private init; } = "";
    public bool IsOpeningPlan { get; private init; }
    public List<HiringWorkflowStageRow> Stages { get; private init; } = [];

    internal static HiringWorkflowRevision Publish(
        Guid organizationId,
        Guid templateId,
        int revision,
        PublishHiringWorkflowTemplate request,
        bool isOpeningPlan = false
    )
    {
        if (
            string.IsNullOrWhiteSpace(request.Name)
            || request.Name.Length > 200
            || request.Stages is not { Count: >= 3 and <= 20 }
            || request.Stages.Any(stage =>
                stage is null
                || string.IsNullOrWhiteSpace(stage.Name)
                || stage.Name.Length > 200
                || stage.ApproverRoles is null
                || stage.ApproverRoles.Count > 10
                || (stage.Kind != HiringStageKind.Assessment && stage.ApproverRoles.Count != 0)
                || stage.ApproverRoles.Any(role =>
                    string.IsNullOrWhiteSpace(role) || role.Length > 200
                )
                || stage.ApproverRoles.Distinct(StringComparer.OrdinalIgnoreCase).Count()
                    != stage.ApproverRoles.Count
                || stage.Interviews is null
                || stage.Interviews.Count > 10
                || (
                    stage.Kind == HiringStageKind.Assessment
                        ? stage.Interviews.Count == 0
                        : stage.Interviews.Count != 0
                )
                || stage.Interviews.Any(interview =>
                    interview is null
                    || string.IsNullOrWhiteSpace(interview.Name)
                    || interview.Name.Length > 200
                    || interview.RequiredAssessorCount is < 1 or > 20
                    || (!isOpeningPlan && interview.KitQuestions is { Count: > 0 })
                )
            )
            || request.Stages[0].Kind != HiringStageKind.ApplicationReview
            || request.Stages[^1].Kind != HiringStageKind.Offer
            || request
                .Stages.Skip(1)
                .SkipLast(1)
                .Any(stage => stage.Kind != HiringStageKind.Assessment)
            || request
                .Stages.DistinctBy(stage => stage.Name, StringComparer.OrdinalIgnoreCase)
                .Count() != request.Stages.Count
        )
            throw new HiringValidationException("hiring.workflow.template-invalid");

        foreach (var activity in request.Stages.SelectMany(stage => stage.Interviews))
            OpeningBlueprintRules.Validate(activity.Blueprint, "");

        return new()
        {
            OrganizationId = organizationId,
            TemplateId = templateId,
            Revision = revision,
            Name = request.Name.Trim(),
            IsOpeningPlan = isOpeningPlan,
            Stages = request
                .Stages.Select(
                    (stage, position) =>
                        HiringWorkflowStageRow.Create(
                            organizationId,
                            templateId,
                            revision,
                            stage,
                            position
                        )
                )
                .ToList(),
        };
    }

    internal HiringWorkflowTemplate ToContract() =>
        new(
            TemplateId,
            Revision,
            Name,
            Stages.OrderBy(stage => stage.Position).Select(stage => stage.ToContract()).ToArray()
        );
}

internal sealed class HiringWorkflowStageRow
{
    public Guid OrganizationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public int Position { get; private init; }
    public string Name { get; private init; } = "";
    public HiringStageKind Kind { get; private init; }
    public string[] ApproverRoles { get; private init; } = [];
    public List<HiringWorkflowInterviewRow> Interviews { get; private init; } = [];

    internal static HiringWorkflowStageRow Create(
        Guid organizationId,
        Guid templateId,
        int revision,
        HiringWorkflowStage stage,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            TemplateId = templateId,
            Revision = revision,
            Position = position,
            Name = stage.Name,
            Kind = stage.Kind,
            ApproverRoles = stage.ApproverRoles.ToArray(),
            Interviews = stage
                .Interviews.Select(
                    (activity, index) =>
                        HiringWorkflowInterviewRow.Create(
                            organizationId,
                            templateId,
                            revision,
                            position,
                            activity,
                            index
                        )
                )
                .ToList(),
        };

    internal HiringWorkflowStage ToContract() =>
        new(
            Name,
            Kind,
            ApproverRoles.ToArray(),
            Interviews
                .OrderBy(interview => interview.Position)
                .Select(interview => interview.ToContract())
                .ToArray()
        );
}

internal sealed class HiringWorkflowInterviewRow
{
    public Guid OrganizationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public int StagePosition { get; private init; }
    public int Position { get; private init; }
    public string Name { get; private init; } = "";
    public string BlueprintName { get; private init; } = "";
    public string Description { get; private init; } = "";
    public int? TotalMinutes { get; private init; }
    public bool RequiresLibraryQuestion { get; private init; }
    public int RequiredAssessorCount { get; private init; }
    public List<HiringWorkflowSectionRow> Sections { get; private init; } = [];
    public List<HiringWorkflowQuestionRow> KitQuestions { get; private init; } = [];

    internal static HiringWorkflowInterviewRow Create(
        Guid organizationId,
        Guid templateId,
        int revision,
        int stagePosition,
        HiringInterviewActivity activity,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            TemplateId = templateId,
            Revision = revision,
            StagePosition = stagePosition,
            Position = position,
            Name = activity.Name,
            BlueprintName = activity.Blueprint.Name,
            Description = activity.Blueprint.Description,
            TotalMinutes = activity.Blueprint.TotalMinutes,
            RequiresLibraryQuestion = activity.RequiresLibraryQuestion,
            RequiredAssessorCount = activity.RequiredAssessorCount,
            KitQuestions = (activity.KitQuestions ?? [])
                .Select(
                    (item, index) =>
                        new HiringWorkflowQuestionRow(
                            organizationId,
                            templateId,
                            revision,
                            stagePosition,
                            position,
                            index,
                            item
                        )
                )
                .ToList(),
            Sections = activity
                .Blueprint.Sections.Select(
                    (section, index) =>
                        HiringWorkflowSectionRow.Create(
                            organizationId,
                            templateId,
                            revision,
                            stagePosition,
                            position,
                            section,
                            index
                        )
                )
                .ToList(),
        };

    internal HiringInterviewActivity ToContract() =>
        new(
            Name,
            new(
                BlueprintName,
                Description,
                TotalMinutes,
                Sections
                    .OrderBy(section => section.Position)
                    .Select(section => section.ToContract())
                    .ToArray()
            ),
            RequiresLibraryQuestion,
            RequiredAssessorCount,
            KitQuestions
                .OrderBy(question => question.Position)
                .Select(question => new HiringKitQuestion(
                    question.SectionKey,
                    question.Slug,
                    question.QuestionRevision,
                    question.Name
                ))
                .ToArray()
        );
}

internal sealed class HiringWorkflowQuestionRow
{
    public Guid OrganizationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public int StagePosition { get; private init; }
    public int InterviewPosition { get; private init; }
    public int Position { get; private init; }
    public string SectionKey { get; private init; } = "";
    public string Slug { get; private init; } = "";
    public int QuestionRevision { get; private init; }
    public string Name { get; private init; } = "";

    private HiringWorkflowQuestionRow() { }

    internal HiringWorkflowQuestionRow(
        Guid organizationId,
        Guid templateId,
        int revision,
        int stagePosition,
        int interviewPosition,
        int position,
        HiringKitQuestion question
    )
    {
        OrganizationId = organizationId;
        TemplateId = templateId;
        Revision = revision;
        StagePosition = stagePosition;
        InterviewPosition = interviewPosition;
        Position = position;
        SectionKey = question.SectionKey;
        Slug = question.Slug;
        QuestionRevision = question.Revision;
        Name = question.Name;
    }
}

internal sealed class HiringWorkflowSectionRow
{
    public Guid OrganizationId { get; private init; }
    public Guid TemplateId { get; private init; }
    public int Revision { get; private init; }
    public int StagePosition { get; private init; }
    public int InterviewPosition { get; private init; }
    public int Position { get; private init; }
    public string Key { get; private init; } = "";
    public string Title { get; private init; } = "";
    public string Objective { get; private init; } = "";
    public string Responsibility { get; private init; } = "";
    public int? Minutes { get; private init; }
    public string[] CriterionSlugs { get; private init; } = [];

    internal static HiringWorkflowSectionRow Create(
        Guid organizationId,
        Guid templateId,
        int revision,
        int stagePosition,
        int interviewPosition,
        OpeningBlueprintSection section,
        int position
    ) =>
        new()
        {
            OrganizationId = organizationId,
            TemplateId = templateId,
            Revision = revision,
            StagePosition = stagePosition,
            InterviewPosition = interviewPosition,
            Position = position,
            Key = section.Key,
            Title = section.Title,
            Objective = section.Objective,
            Responsibility = section.Responsibility,
            Minutes = section.Minutes,
            CriterionSlugs = section.CriterionSlugs.ToArray(),
        };

    internal OpeningBlueprintSection ToContract() =>
        new(Key, Title, Objective, Responsibility, Minutes, CriterionSlugs.ToArray());
}

internal sealed class OpeningHiringWorkflowRow
{
    public Guid OrganizationId { get; private init; }
    public Guid OpeningId { get; private init; }
    public Guid TemplateId { get; private set; }
    public Guid? PlanTemplateId { get; private set; }
    public int Revision { get; private set; }
    public long Version { get; private set; }

    internal static OpeningHiringWorkflowRow Create(Guid organizationId, Guid openingId) =>
        new() { OrganizationId = organizationId, OpeningId = openingId };

    internal void Adopt(HiringWorkflowRevision template, long expectedVersion)
    {
        if (expectedVersion != Version)
            throw new HiringConflictException();

        TemplateId = template.TemplateId;
        PlanTemplateId = null;
        Revision = template.Revision;
        Version++;
    }

    internal void SavePlan(Guid planTemplateId, long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();

        PlanTemplateId = planTemplateId;
        Version++;
    }
}
