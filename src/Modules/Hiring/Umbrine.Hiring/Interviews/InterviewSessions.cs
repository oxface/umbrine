using System.Data;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Hiring.Candidates;
using Umbrine.Hiring.Considerations.Preparation.Authoring;
using Umbrine.Hiring.Contracts.Candidates;
using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviews;
using Umbrine.Hiring.InterviewContent;
using Umbrine.Hiring.Persistence;
using Umbrine.Hiring.Workflows;

namespace Umbrine.Hiring.Interviews;

internal sealed class InterviewSessions(
    HiringDbContext db,
    IInterviewPreparationAuthoring preparation,
    InterviewSessionAccess access,
    CandidateAudit audit,
    TimeProvider clock,
    WorkflowInterviewActivity activities
) : IInterviewSessions, IInterviewSessionConduct
{
    public Task<InterviewSessionDetail> StartAsync(
        string considerationSlug,
        StartInterviewSession request,
        CancellationToken cancellationToken
    ) =>
        MutateAsync(
            IsolationLevel.Serializable,
            async () =>
            {
                await access.EnsureActiveMemberAsync(cancellationToken);
                var target = await preparation.GetTargetAsync(
                    considerationSlug,
                    cancellationToken,
                    request.ActivityKey
                );
                var slot =
                    request.ActivityKey == 0
                        ? ((HiringPipelineCase Pipeline, int Position, int Minimum)?)null
                        : await activities.GetStartSlotAsync(
                            target.ConsiderationId,
                            request.ActivityKey,
                            access.CurrentUserId,
                            cancellationToken
                        );
                if (
                    slot is { } currentSlot
                    && currentSlot.Pipeline.Assessments.SingleOrDefault(row =>
                        row.StagePosition == currentSlot.Pipeline.StagePosition
                        && row.InterviewPosition == currentSlot.Position
                    )
                        is { } retained
                )
                {
                    var existing = await db
                        .InterviewSessions.AsSplitQuery()
                        .SingleAsync(row => row.Id == retained.SessionId, cancellationToken);
                    if (
                        existing.PreparationVersion != request.ExpectedPreparationVersion
                        || existing.SourceVersion != request.ExpectedSourceVersion
                        || existing.SharedContext != request.SharedContext
                    )
                        throw new HiringConflictException();

                    return await ToDetailAsync(existing, cancellationToken);
                }

                var detail = target.Detail;
                if (
                    target.Preparation is null
                    || target.Version != request.ExpectedPreparationVersion
                    || target.SourceVersion != request.ExpectedSourceVersion
                    || detail.IsSourceChanged
                )
                    throw new HiringConflictException();

                if (detail.HasUnavailableActivityMaterials)
                    throw new HiringValidationException(
                        "hiring.workflow.activity-material-unavailable"
                    );

                if (detail.MissingRequiredLibraryQuestion)
                    throw new HiringValidationException(
                        "hiring.workflow.library-question-required"
                    );
                var selectedPeople = target
                    .Preparation.Sections.SelectMany(x => x.ParticipantIds)
                    .Distinct()
                    .ToHashSet();
                var sectionCriteria = target
                    .Preparation.Sections.SelectMany(section => section.CriterionSlugs)
                    .ToHashSet(StringComparer.Ordinal);
                var criteria = target
                    .Blueprint.Opening.Source.Criteria.Where(source =>
                        target.ActivityKey == 0
                            ? !target.Blueprint.Opening.Draft.Requirements.Any(x =>
                                x.CriterionSlug == source.CriterionSlug && x.IsExcluded
                            )
                            : sectionCriteria.Contains(source.CriterionSlug)
                    )
                    .Select(source =>
                    {
                        var requirement =
                            target.Blueprint.Opening.Draft.Requirements.SingleOrDefault(x =>
                                x.CriterionSlug == source.CriterionSlug
                            );
                        return new InterviewCriterion(
                            source.CriterionSlug,
                            source.Revision,
                            source.Content,
                            requirement?.TargetLevelKey,
                            requirement?.AssessmentNotes ?? ""
                        );
                    })
                    .ToArray();
                var snapshot = new InterviewSessionSnapshot(
                    target.ConsiderationId,
                    target.Case.Candidate.Name,
                    target.Case.Opening.Name,
                    target.Preparation,
                    target.SourceVersion,
                    criteria,
                    target
                        .Pool.Members.Where(x => selectedPeople.Contains(x.PersonId))
                        .Select(x => new InterviewParticipantIdentity(x.PersonId, x.DisplayName))
                        .ToArray()
                )
                {
                    OpeningDescription = target.Blueprint.Opening.Draft.Description,
                };
                var session = InterviewSession.Create(
                    db.RequiredOrganization,
                    access.CurrentUserId,
                    snapshot,
                    request.SharedContext,
                    clock.GetUtcNow()
                );
                var selectedSlugs = target
                    .Preparation.Sections.SelectMany(x => x.Materials)
                    .Select(x => x.Slug)
                    .Distinct()
                    .ToArray();
                var items = await db
                    .InterviewContent.Where(x => selectedSlugs.Contains(x.Slug))
                    .ToDictionaryAsync(x => x.Slug, x => x.Id, cancellationToken);
                foreach (var section in session.Sections)
                foreach (
                    var material in target
                        .Preparation.Sections.Single(x => x.Key == section.Key)
                        .Materials
                )
                    section.RetainMaterial(items[material.Slug], material);
                if (slot is { } stageSlot)
                {
                    var linked = await access.ShareableAccountsAsync(cancellationToken);
                    var assessorIds = await activities.ResolveAssessorsAsync(
                        selectedPeople,
                        linked,
                        stageSlot.Minimum,
                        cancellationToken
                    );
                    foreach (var participant in session.Participants)
                        session.SetSharing(
                            participant.PersonId,
                            linked[participant.PersonId],
                            session.Version,
                            clock.GetUtcNow()
                        );

                    stageSlot.Pipeline.AttachSession(stageSlot.Position, session.Id, assessorIds);
                    audit.Stage(
                        "consideration",
                        target.ConsiderationId,
                        "consideration.workflow-interview-attached",
                        new
                        {
                            stageSlot.Pipeline.StagePosition,
                            stageSlot.Position,
                            session.Slug,
                            AssessorIds = assessorIds,
                        }
                    );
                }

                db.InterviewSessions.Add(session);
                audit.Stage(
                    "interview-session",
                    session.Id,
                    "interview.started",
                    new
                    {
                        session.Name,
                        session.CandidateName,
                        session.OpeningName,
                        session.PreparationVersion,
                        session.SourceVersion,
                        session.SharedContext,
                    }
                );
                await db.SaveChangesAsync(cancellationToken);
                return await ToDetailAsync(session, cancellationToken);
            },
            cancellationToken
        );

    public async Task<PagedResult<InterviewSessionSummary>> ListAsync(
        PageRequest page,
        string? search,
        string? considerationSlug,
        CancellationToken cancellationToken
    )
    {
        var personIds = await access.SharedPersonIdsAsync(cancellationToken);
        var query = InterviewSessionQueries
            .Visible(db, access.CurrentUserId, personIds)
            .AsNoTracking()
            .IgnoreAutoIncludes();
        if (!string.IsNullOrWhiteSpace(considerationSlug))
            query = query.Where(x =>
                db.Considerations.Any(c => c.Id == x.ConsiderationId && c.Slug == considerationSlug)
            );
        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = "%" + search.Trim() + "%";
            query = query.Where(x =>
                EF.Functions.ILike(x.CandidateName, pattern)
                || EF.Functions.ILike(x.OpeningName, pattern)
            );
        }

        var count = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(x => x.StartedAt)
            .ThenByDescending(x => x.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(x => new InterviewSessionSummary(
                x.Slug,
                x.CandidateName,
                x.OpeningName,
                x.Name,
                x.StartedAt,
                x.ActivityKey
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, count);
    }

    public async Task<InterviewSessionDetail> GetAsync(
        string slug,
        CancellationToken cancellationToken
    ) => await ToDetailAsync(await access.GetAsync(slug, cancellationToken), cancellationToken);

    public Task<InterviewSessionDetail> ShareAsync(
        string slug,
        ShareInterviewSession request,
        CancellationToken cancellationToken
    ) =>
        MutateAsync(
            IsolationLevel.RepeatableRead,
            async () =>
            {
                var session = await access.GetAsync(slug, cancellationToken);
                if (!await access.CanManageAsync(session, cancellationToken))
                    throw new AccessDeniedException();
                Guid? userId = null;
                if (request.IsShared)
                {
                    var accounts = await access.ShareableAccountsAsync(cancellationToken);
                    userId = accounts.TryGetValue(request.PersonId, out var accountId)
                        ? accountId
                        : throw new HiringValidationException(
                            "hiring.interview.account-unavailable"
                        );
                }

                session.SetSharing(
                    request.PersonId,
                    userId,
                    request.ExpectedVersion,
                    clock.GetUtcNow()
                );
                audit.Stage(
                    "interview-session",
                    session.Id,
                    "interview.sharing-changed",
                    new
                    {
                        request.PersonId,
                        DisplayName = session
                            .Participants.Single(x => x.PersonId == request.PersonId)
                            .DisplayName,
                        request.IsShared,
                    }
                );
                await db.SaveChangesAsync(cancellationToken);
                return await ToDetailAsync(session, cancellationToken);
            },
            cancellationToken
        );

    public Task<InterviewSessionDetail> ChangeClockAsync(
        string slug,
        ChangeInterviewClock request,
        CancellationToken cancellationToken
    ) =>
        MutateAsync(
            IsolationLevel.RepeatableRead,
            async () =>
            {
                var session = await access.GetAsync(slug, cancellationToken);
                if (!await access.CanManageAsync(session, cancellationToken))
                    throw new AccessDeniedException();
                var changedAt = clock.GetUtcNow();
                session.ChangeClock(request, changedAt);
                audit.Stage(
                    "interview-session",
                    session.Id,
                    "interview.clock-changed",
                    new
                    {
                        request.Action,
                        request.SectionKey,
                        request.MaterialSlug,
                        session.ClockStatus,
                        ChangedAt = changedAt,
                    }
                );
                await db.SaveChangesAsync(cancellationToken);
                return await ToDetailAsync(session, cancellationToken);
            },
            cancellationToken
        );

    public Task<InterviewSessionDetail> UpdateReferenceAsync(
        string slug,
        UpdateInterviewReference request,
        CancellationToken cancellationToken
    ) =>
        MutateAsync(
            IsolationLevel.RepeatableRead,
            async () =>
            {
                var session = await access.GetAsync(slug, cancellationToken);
                if (!await access.CanManageAsync(session, cancellationToken))
                    throw new AccessDeniedException();
                session.UpdateReference(request);
                audit.Stage(
                    "interview-session",
                    session.Id,
                    "interview.reference-updated",
                    new { session.SharedContext }
                );
                await db.SaveChangesAsync(cancellationToken);
                return await ToDetailAsync(session, cancellationToken);
            },
            cancellationToken
        );

    public async Task<InterviewNotes> GetNotesAsync(
        string slug,
        CancellationToken cancellationToken
    )
    {
        var session = await access.GetAsync(slug, cancellationToken);
        var notes = await FindNotesAsync(session.Id, cancellationToken);
        return notes is null ? new(0, "", []) : ToNotes(notes);
    }

    public Task<InterviewNotes> SaveNotesAsync(
        string slug,
        SaveInterviewNotes request,
        CancellationToken cancellationToken
    ) =>
        MutateAsync(
            IsolationLevel.RepeatableRead,
            async () =>
            {
                var session = await access.GetAsync(slug, cancellationToken);
                var notes = await FindNotesAsync(session.Id, cancellationToken);
                if (notes is null)
                {
                    notes = InterviewNotesRecord.Create(session, access.CurrentUserId);
                    db.InterviewNotes.Add(notes);
                }

                notes.Save(session, request);
                var result = ToNotes(notes);
                // Separate subject and authorization from session history: never expose working evidence to peers or organizers.
                audit.Stage("interview-notes", notes.Id, "interview.notes-saved", result);
                await db.SaveChangesAsync(cancellationToken);
                return result;
            },
            cancellationToken
        );

    public async Task<PagedResult<CandidateHistoryEntry>> GetHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var session = await access.GetAsync(slug, cancellationToken);
        return await audit.ReadAsync("interview-session", session.Id, page, cancellationToken);
    }

    public async Task<PagedResult<CandidateHistoryEntry>> GetNotesHistoryAsync(
        string slug,
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var session = await access.GetAsync(slug, cancellationToken);
        var notes = await FindNotesAsync(session.Id, cancellationToken);
        return notes is null
            ? new([], page.PageIndex, page.PageSize, 0)
            : await audit.ReadAsync("interview-notes", notes.Id, page, cancellationToken);
    }

    private Task<InterviewNotesRecord?> FindNotesAsync(
        Guid sessionId,
        CancellationToken cancellationToken
    ) =>
        db
            .InterviewNotes.AsSplitQuery()
            .SingleOrDefaultAsync(
                x => x.SessionId == sessionId && x.OwnerId == access.CurrentUserId,
                cancellationToken
            );

    private static InterviewNotes ToNotes(InterviewNotesRecord notes) =>
        new(
            notes.Version,
            notes.GeneralNotes,
            notes
                .Evidence.OrderBy(x => x.Position)
                .Select(x => new InterviewEvidence(
                    x.Id,
                    x.SectionKey,
                    x.CriterionSlug,
                    x.MaterialSlug,
                    x.Text
                ))
                .ToArray()
        );

    private async Task<InterviewSessionDetail> ToDetailAsync(
        InterviewSession session,
        CancellationToken cancellationToken
    )
    {
        var canManage = await access.CanManageAsync(session, cancellationToken);
        var accounts = await access.ShareableAccountsAsync(cancellationToken);
        var participants = new List<InterviewParticipant>();
        foreach (var participant in session.Participants)
        {
            Guid? currentAccount = accounts.TryGetValue(participant.PersonId, out var accountId)
                ? accountId
                : null;
            participants.Add(
                new(
                    participant.PersonId,
                    participant.DisplayName,
                    participant.SharedUserId is not null
                        && participant.SharedUserId == currentAccount,
                    canManage && currentAccount is not null
                )
            );
        }

        var itemIds = session
            .Sections.SelectMany(x => x.Materials)
            .Select(x => x.ItemId)
            .Distinct()
            .ToArray();
        var revisions = await db
            .InterviewContentRevisions.AsNoTracking()
            .AsSplitQuery()
            .Where(x => itemIds.Contains(x.ItemId))
            .ToArrayAsync(cancellationToken);
        var sections = session
            .Sections.OrderBy(x => x.Position)
            .Select(section => new InterviewSessionSection(
                section.Key,
                section.Title,
                section.Objective,
                section.Responsibility,
                section.Minutes,
                section.DeliveryNotes,
                section.CriterionSlugs,
                section.ParticipantIds,
                section
                    .Materials.OrderBy(x => x.Position)
                    .Select(material => new InterviewMaterial(
                        material.Slug,
                        material.Revision,
                        material.PersonId,
                        material.IsBackup,
                        material.Rationale,
                        revisions
                            .Single(x =>
                                x.ItemId == material.ItemId && x.Number == material.Revision
                            )
                            .ToDraft()
                    )
                    {
                        DiscussionGuide = material.DiscussionGuide,
                        PlannedMinutes = material.PlannedMinutes,
                    })
                    .ToArray()
            ))
            .ToArray();
        return new(
            session.Slug,
            session.Version,
            session.CandidateName,
            session.OpeningName,
            session.Name,
            session.TotalMinutes,
            session.StartedAt,
            session.SharedContext,
            new(
                session.ClockStatus,
                clock.GetUtcNow(),
                session
                    .TimeSlices.OrderBy(x => x.StartedAt)
                    .ThenBy(x => x.Id)
                    .Select(x => new InterviewTimeSlice(
                        x.SectionKey,
                        x.MaterialSlug,
                        x.StartedAt,
                        x.EndedAt
                    ))
                    .ToArray()
            ),
            canManage || await access.CanReturnToWorkflowAsync(session, cancellationToken)
                ? await db
                    .Considerations.Where(x => x.Id == session.ConsiderationId)
                    .Select(x => x.Slug)
                    .SingleAsync(cancellationToken)
                : null,
            canManage,
            session.PreparationVersion,
            participants,
            session
                .Criteria.Select(x => new InterviewCriterion(
                    x.Slug,
                    x.Revision,
                    new(
                        x.Name,
                        x.Description,
                        x.Levels.OrderBy(l => l.Position)
                            .Select(l => new RubricLevelDraft(l.Key, l.Label, l.Description))
                            .ToArray()
                    ),
                    x.TargetLevelKey,
                    x.AssessmentNotes
                ))
                .ToArray(),
            sections
        )
        {
            OpeningDescription = session.OpeningDescription,
            ActivityKey = session.ActivityKey,
            StageHandoffs = await activities.ReadHandoffsAsync(
                session,
                access.CurrentUserId,
                cancellationToken
            ),
        };
    }

    private async Task<T> MutateAsync<T>(
        IsolationLevel isolationLevel,
        Func<Task<T>> operation,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Starting is serializable, because it reads the preparation and its sources without locks.
            // Every other change needs only one snapshot: the session version refuses a second control of
            // the session, and the notes version and the unique index on the author a second notes save.
            // Serializable reads would also refuse independent organizations and authors.
            // The admitted Personnel directory independently checks the current account link and membership.
            await using var transaction = await db.Database.BeginTransactionAsync(
                isolationLevel,
                cancellationToken
            );
            var result = await operation();
            await transaction.CommitAsync(cancellationToken);
            return result;
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new HiringConflictException();
        }
        catch (Exception exception)
            when (exception.GetBaseException()
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.SerializationFailure
                            or PostgresErrorCodes.DeadlockDetected
                            or PostgresErrorCodes.UniqueViolation
                    }
            )
        {
            throw new HiringConflictException();
        }
    }
}
