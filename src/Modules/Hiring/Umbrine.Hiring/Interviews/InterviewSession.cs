using System.Security.Cryptography;
using Umbrine.Hiring.Considerations.Preparation;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;

namespace Umbrine.Hiring.Interviews;

/// <summary>Resolved inputs for an immutable interview plan; no authorization or source loading occurs in the aggregate.</summary>
internal sealed record InterviewSessionSnapshot(
    Guid ConsiderationId,
    string CandidateName,
    string OpeningName,
    InterviewPreparation Preparation,
    string SourceVersion,
    IReadOnlyList<InterviewCriterionSnapshot> Criteria,
    IReadOnlyList<InterviewParticipantIdentity> Participants
)
{
    public string OpeningDescription { get; init; } = "";
}

/// <summary>An Opening criterion's resolved rubric at session start, with the Opening's saved target,
/// which can be stale for this rubric.</summary>
internal sealed record InterviewCriterionSnapshot(
    string Slug,
    int Revision,
    CriterionDraft Content,
    string? OpeningTargetLevelKey,
    string AssessmentNotes
);

internal sealed record InterviewParticipantIdentity(Guid PersonId, string DisplayName);

internal sealed class InterviewSession
{
    public Guid OrganizationId { get; private set; }
    public Guid Id { get; private set; }
    public string Slug { get; private set; } = "";
    public Guid ConsiderationId { get; private set; }
    public int ActivityKey { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Version { get; private set; } = 1;
    public string CandidateName { get; private set; } = "";
    public string OpeningName { get; private set; } = "";
    public string OpeningDescription { get; private set; } = "";
    public string Name { get; private set; } = "";
    public int? TotalMinutes { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public long PreparationVersion { get; private set; }
    public string SourceVersion { get; private set; } = "";
    public string SharedContext { get; private set; } = "";
    public InterviewClockStatus ClockStatus { get; private set; } = InterviewClockStatus.NotStarted;
    private List<SessionTimeSlice> timeSlices = [];
    public IReadOnlyList<SessionTimeSlice> TimeSlices => timeSlices.AsReadOnly();
    private List<SessionSection> sections = [];
    private List<SessionCriterion> criteria = [];
    private List<SessionParticipant> participants = [];
    public IReadOnlyList<SessionSection> Sections => sections.AsReadOnly();
    public IReadOnlyList<SessionCriterion> Criteria => criteria.AsReadOnly();
    public IReadOnlyList<SessionParticipant> Participants => participants.AsReadOnly();

    internal static InterviewSession Create(
        Guid organization,
        Guid owner,
        InterviewSessionSnapshot snapshot,
        string sharedContext,
        DateTimeOffset now
    )
    {
        if (sharedContext is null || sharedContext.Length > 128000)
            throw new HiringValidationException("hiring.interview.context-invalid");
        var preparation = snapshot.Preparation;
        if (preparation.Sections.Count == 0)
            throw new HiringValidationException("hiring.interview.preparation-required");
        var session = new InterviewSession
        {
            OrganizationId = organization,
            Id = Guid.CreateVersion7(now),
            Slug = "interview-" + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(8)),
            ConsiderationId = snapshot.ConsiderationId,
            ActivityKey = preparation.ActivityKey,
            OwnerId = owner,
            CandidateName = snapshot.CandidateName,
            OpeningName = snapshot.OpeningName,
            OpeningDescription = snapshot.OpeningDescription,
            Name = preparation.Name,
            TotalMinutes = preparation.TotalMinutes,
            StartedAt = now,
            PreparationVersion = preparation.Version,
            SourceVersion = snapshot.SourceVersion,
            SharedContext = sharedContext,
        };
        session.sections = preparation
            .Sections.Select(section => SessionSection.Create(session, section))
            .ToList();
        session.criteria = snapshot
            .Criteria.Select(source => SessionCriterion.Create(session, source))
            .ToList();
        session.participants = snapshot
            .Participants.Select(person =>
                SessionParticipant.Create(session, person.PersonId, person.DisplayName)
            )
            .ToList();
        return session;
    }

    internal void UpdateReference(UpdateInterviewReference request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        if (request.SharedContext is null || request.SharedContext.Length > 128000)
            throw new HiringValidationException("hiring.interview.context-invalid");
        SharedContext = request.SharedContext;
        Version++;
    }

    internal void ChangeClock(ChangeInterviewClock request, DateTimeOffset now)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        if (
            !Enum.IsDefined(request.Action)
            || (
                ClockStatus == InterviewClockStatus.Finished
                && request.Action != InterviewClockAction.Start
            )
        )
            throw new HiringValidationException("hiring.interview.clock-invalid");
        if (request.Action == InterviewClockAction.Start)
        {
            var section = sections.SingleOrDefault(x => x.Key == request.SectionKey)
                ?? throw new HiringValidationException("hiring.interview.reference-invalid");
            if (
                request.MaterialSlug is not null
                && !section.Materials.Any(x => x.Slug == request.MaterialSlug)
            )
                throw new HiringValidationException("hiring.interview.reference-invalid");
            var active = timeSlices.SingleOrDefault(x => x.EndedAt is null);
            if (
                active is not null
                && active.SectionKey == request.SectionKey
                && active.MaterialSlug == request.MaterialSlug
            )
                throw new HiringValidationException("hiring.interview.clock-invalid");
            if (timeSlices.Count >= 2000)
                throw new HiringValidationException("hiring.interview.clock-invalid");
            active?.End(now);
            timeSlices.Add(SessionTimeSlice.Start(this, section.Key, request.MaterialSlug, now));
            ClockStatus = InterviewClockStatus.Running;
        }
        else
        {
            if (
                request.SectionKey is not null
                || request.MaterialSlug is not null
                || (
                    request.Action == InterviewClockAction.Pause
                    && ClockStatus != InterviewClockStatus.Running
                )
            )
                throw new HiringValidationException("hiring.interview.clock-invalid");
            timeSlices.SingleOrDefault(x => x.EndedAt is null)?.End(now);
            ClockStatus =
                request.Action == InterviewClockAction.Finish
                    ? InterviewClockStatus.Finished
                    : InterviewClockStatus.Paused;
        }

        Version++;
    }

    internal void SetSharing(Guid personId, Guid? userId, long expectedVersion, DateTimeOffset now)
    {
        if (Version != expectedVersion)
            throw new HiringConflictException();
        var participant = participants.SingleOrDefault(x => x.PersonId == personId)
            ?? throw new HiringValidationException("hiring.interview.participant-invalid");
        participant.SetSharedAccount(userId, now);
        Version++;
    }
}

internal sealed class SessionParticipant
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid PersonId { get; private set; }
    public string DisplayName { get; private set; } = "";
    public Guid? SharedUserId { get; private set; }
    public DateTimeOffset? SharedAt { get; private set; }

    internal static SessionParticipant Create(
        InterviewSession session,
        Guid personId,
        string name
    ) =>
        new()
        {
            OrganizationId = session.OrganizationId,
            SessionId = session.Id,
            PersonId = personId,
            DisplayName = name,
        };

    internal void SetSharedAccount(Guid? userId, DateTimeOffset now)
    {
        if (SharedUserId == userId)
            return;

        SharedUserId = userId;
        SharedAt = userId.HasValue ? now : null;
    }
}

internal sealed class SessionSection
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public string Key { get; private set; } = "";
    public int Position { get; private set; }
    public string Title { get; private set; } = "";
    public string Objective { get; private set; } = "";
    public string Responsibility { get; private set; } = "";
    public int? Minutes { get; private set; }
    public string DeliveryNotes { get; private set; } = "";
    private string[] criterionSlugs = [];
    private Guid[] participantIds = [];
    public IReadOnlyList<string> CriterionSlugs => Array.AsReadOnly(criterionSlugs);
    public IReadOnlyList<Guid> ParticipantIds => Array.AsReadOnly(participantIds);
    private List<SessionMaterial> materials = [];
    public IReadOnlyList<SessionMaterial> Materials => materials.AsReadOnly();

    internal static SessionSection Create(InterviewSession session, PreparedSection section) =>
        new()
        {
            OrganizationId = session.OrganizationId,
            SessionId = session.Id,
            Key = section.Key,
            Position = section.Position,
            Title = section.Title,
            Objective = section.Objective,
            Responsibility = section.Responsibility,
            Minutes = section.Minutes,
            DeliveryNotes = section.DeliveryNotes,
            criterionSlugs = section.CriterionSlugs.ToArray(),
            participantIds = section.ParticipantIds.ToArray(),
        };

    internal void RetainMaterial(Guid itemId, PreparedMaterialRow material) =>
        materials.Add(SessionMaterial.Create(this, itemId, material));
}

internal sealed class SessionMaterial
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public string SectionKey { get; private set; } = "";
    public Guid ItemId { get; private set; }
    public string Slug { get; private set; } = "";
    public int Revision { get; private set; }
    public Guid PersonId { get; private set; }
    public bool IsBackup { get; private set; }
    public string Rationale { get; private set; } = "";
    public string DiscussionGuide { get; private set; } = "";
    public int? PlannedMinutes { get; private set; }
    public int Position { get; private set; }

    internal static SessionMaterial Create(
        SessionSection section,
        Guid itemId,
        PreparedMaterialRow material
    ) =>
        new()
        {
            OrganizationId = section.OrganizationId,
            SessionId = section.SessionId,
            SectionKey = section.Key,
            ItemId = itemId,
            Slug = material.Slug,
            Revision = material.Revision,
            PersonId = material.PersonId,
            IsBackup = material.IsBackup,
            Rationale = material.Rationale,
            DiscussionGuide = material.DiscussionGuide,
            PlannedMinutes = material.PlannedMinutes,
            Position = material.Position,
        };
}

internal sealed class SessionCriterion
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public string Slug { get; private set; } = "";
    public int Revision { get; private set; }
    public string Name { get; private set; } = "";
    public string Description { get; private set; } = "";
    public string? TargetLevelKey { get; private set; }
    public string? UnresolvedTargetLevelKey { get; private set; }
    public string AssessmentNotes { get; private set; } = "";
    private List<SessionRubricLevel> levels = [];
    public IReadOnlyList<SessionRubricLevel> Levels => levels.AsReadOnly();

    /// <remarks>Only an exact level of the retained rubric becomes the assessment target. A stale Opening
    /// target stays visible as unresolved and is never compared; null still means no target.</remarks>
    internal static SessionCriterion Create(
        InterviewSession session,
        InterviewCriterionSnapshot source
    )
    {
        var target = source.OpeningTargetLevelKey;
        var resolved = target is not null && source.Content.Levels.Any(x => x.Key == target);

        return new()
        {
            OrganizationId = session.OrganizationId,
            SessionId = session.Id,
            Slug = source.Slug,
            Revision = source.Revision,
            Name = source.Content.Name,
            Description = source.Content.Description,
            TargetLevelKey = resolved ? target : null,
            UnresolvedTargetLevelKey = resolved ? null : target,
            AssessmentNotes = source.AssessmentNotes,
            levels = source
                .Content.Levels.Select(
                    (level, position) =>
                        SessionRubricLevel.Create(session, source.Slug, level, position)
                )
                .ToList(),
        };
    }
}

internal sealed class SessionRubricLevel
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public string CriterionSlug { get; private set; } = "";
    public string Key { get; private set; } = "";
    public string Label { get; private set; } = "";
    public string Description { get; private set; } = "";
    public int Position { get; private set; }

    internal static SessionRubricLevel Create(
        InterviewSession session,
        string slug,
        RubricLevelDraft level,
        int position
    ) =>
        new()
        {
            OrganizationId = session.OrganizationId,
            SessionId = session.Id,
            CriterionSlug = slug,
            Key = level.Key,
            Label = level.Label,
            Description = level.Description,
            Position = position,
        };
}
