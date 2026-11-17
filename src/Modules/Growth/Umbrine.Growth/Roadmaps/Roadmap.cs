using System.Security.Cryptography;
using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Roadmaps;

internal sealed class Roadmap
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid PersonId { get; private set; }
    public string Title { get; private set; } = "";
    public RoadmapState State { get; private set; } = RoadmapState.Active;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? ClosedAt { get; private set; }
    public long Version { get; private set; } = 1;
    public RoadmapPlanData Content { get; private set; } = new();

    internal static Roadmap Create(
        Guid organizationId,
        Guid personId,
        DateTimeOffset now,
        IReadOnlyList<RoadmapBaseline>? baselines = null
    ) =>
        new()
        {
            OrganizationId = organizationId,
            PersonId = personId,
            Id = Guid.CreateVersion7(now),
            CreatedAt = now,
            Content = new() { Baselines = baselines?.ToList() ?? [] },
        };

    internal void Save(SaveRoadmapPlan request)
    {
        RequireActive();
        if (Version != request.ExpectedVersion)
            throw new GrowthConflictException();
        if (request.Title is null || request.Title.Length > 200)
            throw new GrowthValidationException("growth.roadmap.title-invalid");
        Title = request.Title;
        Content = RoadmapPlanData.From(request.Content);
        Version++;
    }

    internal void Close(long expectedVersion, DateTimeOffset now)
    {
        RequireActive();
        if (Version != expectedVersion)
            throw new GrowthConflictException();
        State = RoadmapState.Closed;
        ClosedAt = now;
        Version++;
    }

    internal void RequireActive()
    {
        if (State != RoadmapState.Active)
            throw new GrowthConflictException();
    }
}

internal sealed class RoadmapPlanData
{
    public RoadmapProfileReference? TargetProfile { get; set; }
    public DateOnly? StartsOn { get; set; }
    public DateOnly? EndsOn { get; set; }
    public DateOnly? NextReviewOn { get; set; }
    public string Notes { get; set; } = "";
    public List<RoadmapBaseline> Baselines { get; set; } = [];

    internal static RoadmapPlanData From(RoadmapPlan content) =>
        new()
        {
            TargetProfile = content.TargetProfile,
            StartsOn = content.StartsOn,
            EndsOn = content.EndsOn,
            NextReviewOn = content.NextReviewOn,
            Notes = content.Notes,
            Baselines = content.Baselines.ToList(),
        };
}

internal sealed class RoadmapObjective
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public Guid RoadmapId { get; private set; }
    public string Slug { get; private set; } = "";
    public long Version { get; private set; } = 1;
    public RoadmapObjectiveState State { get; private set; } = RoadmapObjectiveState.Planned;
    public RoadmapObjectiveData Content { get; private set; } = new();
    public DateTimeOffset? CompletedAt { get; private set; }
    public string CompletionDescription { get; private set; } = "";
    public string CancellationReason { get; private set; } = "";

    internal static RoadmapObjective Create(Roadmap roadmap, DateTimeOffset now) =>
        new()
        {
            OrganizationId = roadmap.OrganizationId,
            RoadmapId = roadmap.Id,
            Id = Guid.CreateVersion7(now),
            Slug = "objective-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
        };

    internal void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Save(RoadmapObjectiveDraft content, long expectedVersion)
    {
        EnsureVersion(expectedVersion);
        RequireUnfinished();
        Content = RoadmapObjectiveData.From(content);
        Version++;
    }

    internal void Start(long expectedVersion)
    {
        EnsureVersion(expectedVersion);
        if (State != RoadmapObjectiveState.Planned)
            throw new GrowthConflictException();
        State = RoadmapObjectiveState.InProgress;
        Version++;
    }

    internal void Complete(CompleteRoadmapObjective request, DateTimeOffset now)
    {
        EnsureVersion(request.ExpectedVersion);
        RequireUnfinished();
        if (
            string.IsNullOrWhiteSpace(Content.Title)
            || string.IsNullOrWhiteSpace(Content.Activities)
            || string.IsNullOrWhiteSpace(request.Description)
            || request.Description.Length > 16000
        )
            throw new GrowthValidationException("growth.objective.completion-incomplete");
        State = RoadmapObjectiveState.SelfCompleted;
        CompletedAt = now;
        CompletionDescription = request.Description;
        Version++;
    }

    internal void Reopen(long expectedVersion)
    {
        EnsureVersion(expectedVersion);
        if (State is not (RoadmapObjectiveState.SelfCompleted or RoadmapObjectiveState.Cancelled))
            throw new GrowthConflictException();
        State = RoadmapObjectiveState.InProgress;
        CompletedAt = null;
        CompletionDescription = "";
        CancellationReason = "";
        Version++;
    }

    internal void Cancel(CancelRoadmapObjective request)
    {
        EnsureVersion(request.ExpectedVersion);
        RequireUnfinished();
        if (string.IsNullOrWhiteSpace(request.Reason) || request.Reason.Length > 16000)
            throw new GrowthValidationException("growth.objective.reason-required");
        State = RoadmapObjectiveState.Cancelled;
        CancellationReason = request.Reason;
        Version++;
    }

    internal void Accept(string description, DateTimeOffset now)
    {
        if (State is RoadmapObjectiveState.Accepted or RoadmapObjectiveState.Cancelled)
            throw new GrowthConflictException();
        State = RoadmapObjectiveState.Accepted;
        CompletedAt = now;
        CompletionDescription = description;
        Version++;
    }

    private void RequireUnfinished()
    {
        if (State is not (RoadmapObjectiveState.Planned or RoadmapObjectiveState.InProgress))
            throw new GrowthConflictException();
    }
}

internal sealed class RoadmapObjectiveData
{
    public string Title { get; set; } = "";
    public string Activities { get; set; } = "";
    public string EvidenceExpectations { get; set; } = "";
    public DateOnly? DueOn { get; set; }
    public List<ObjectiveRequirement> Requirements { get; set; } = [];
    public List<RoadmapProgressData> Progress { get; set; } = [];

    internal static RoadmapObjectiveData From(RoadmapObjectiveDraft content) =>
        new()
        {
            Title = content.Title,
            Activities = content.Activities,
            EvidenceExpectations = content.EvidenceExpectations,
            DueOn = content.DueOn,
            Requirements = content.Requirements.ToList(),
            Progress = content
                .Progress.Select(entry => new RoadmapProgressData
                {
                    Key = entry.Key,
                    RecordedOn = entry.RecordedOn,
                    Notes = entry.Notes,
                    Evidence = entry.Evidence.ToList(),
                })
                .ToList(),
        };
}

internal sealed class RoadmapProgressData
{
    public string Key { get; set; } = "";
    public DateOnly RecordedOn { get; set; }
    public string Notes { get; set; } = "";
    public List<RoadmapEvidence> Evidence { get; set; } = [];
}
