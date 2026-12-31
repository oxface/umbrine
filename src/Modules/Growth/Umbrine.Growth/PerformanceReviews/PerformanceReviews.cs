using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Growth.Auditing;
using Umbrine.Growth.Contracts;
using Umbrine.Growth.Persistence;
using Umbrine.Personnel.Contracts;

namespace Umbrine.Growth.PerformanceReviews;

internal sealed partial class PerformanceReviews(
    GrowthDbContext db,
    IBusinessPermissions permissions,
    IOrganizationMemberDirectory members,
    IOrganizationAccess organizations,
    IBusinessResponsibilityReadiness readiness,
    IPersonnelDirectory people,
    IPersonnelResponsibilities responsibilities,
    IDirectManagerDirectory directManagers,
    IPersonJobProfileDirectory personProfiles,
    IJobProfileDirectory jobProfiles,
    IActorContextAccessor actors,
    GrowthAudit audit,
    Mentoring.MentoringAccess mentoringAccess,
    Experience.PracticalExperience practicalExperience,
    TimeProvider clock,
    Assistance.ReviewDraftRunner draftRunner,
    Umbrine.Inference.IInferenceChatClients inferenceClients,
    Umbrine.Inference.Allowance.IInferenceAllowance allowance
)
    : IPerformanceReviews,
        IPerformanceReviewRequests,
        IPerformanceReviewRecurrence,
        IPerformanceReviewMeetings,
        IConfirmedSkillLevels,
        ISupportingPerformanceReviews
{
    private sealed record Admission(
        Guid UserId,
        string Name,
        bool Employee,
        bool Prepare,
        bool Contribute,
        bool Consolidate,
        bool Approve,
        bool Return,
        bool Cancel
    );

    private async Task<(Guid Id, string Name)> ActorAsync(CancellationToken cancellationToken)
    {
        var actor = actors.Current.RequireIdentifiedActor();
        if (actor.Kind != ActorKind.Human || !Guid.TryParse(actor.Id!.Value, out var id))
            throw new AccessDeniedException();
        var member = await members.FindAsync(id, cancellationToken);
        if (member is not { IsActive: true })
            throw new AccessDeniedException();
        return (id, member.DisplayName);
    }

    private async Task<Admission> AdmitAsync(
        PerformanceReview row,
        CancellationToken cancellationToken
    )
    {
        var (user, name) = await ActorAsync(cancellationToken);
        var employee = (await people.FindByUserAsync(user, cancellationToken))?.Id == row.PersonId;

        if (employee && row.EmployeePreparationPrivate)
            throw new AccessDeniedException();

        // Only the current link acts as the employee. Every account that is or was linked to the
        // person is the subject, which never acts as HR or reviewer on their own review, even
        // when assigned to themselves.
        var subject =
            employee || await IsSubjectAccountAsync(row.PersonId, user, cancellationToken);
        var hr =
            !subject
            && await responsibilities.IsResponsibleHrAsync(row.PersonId, user, cancellationToken);
        async Task<bool> AllowedAsync(string permission) =>
            await permissions.IsAllowedAsync(permission, cancellationToken);
        var prepare = hr && await AllowedAsync(PerformanceReviewPermissions.Prepare);
        var contribute =
            (employee || !subject)
            && row.Participants.Any(x =>
                x.IsActive
                && x.UserId == user
                && (row.State == PerformanceReviewState.Draft || x.IsSelfAssessment == employee)
            )
            && await AllowedAsync(ContributionPermission(employee));
        var consolidate =
            !subject
            && row.ConsolidatorUserId == user
            && await AllowedAsync(PerformanceReviewPermissions.Consolidate);
        var approve =
            !subject
            && row.ApproverUserId == user
            && await AllowedAsync(PerformanceReviewPermissions.Approve);
        var returns =
            !subject
            && (row.CoordinatorUserIds.Contains(user) || row.ConsolidatorUserId == user || hr)
            && await AllowedAsync(PerformanceReviewPermissions.ReturnStage);
        var cancel = hr && await AllowedAsync(PerformanceReviewPermissions.Cancel);
        if (
            !(
                prepare
                || contribute
                || consolidate
                || approve
                || returns
                || cancel
                || (employee && await AllowedAsync(GrowthPermissions.ManageOwnRoadmap))
            )
        )
            throw new AccessDeniedException();
        return new(
            user,
            name,
            employee,
            prepare,
            contribute,
            consolidate,
            approve,
            returns,
            cancel
        );
    }

    private async Task<PerformanceReview> RequiredAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db
            .PerformanceReviews.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
        ?? throw new GrowthNotFoundException();

    // Separation-of-duties checks: true for every account that is or was linked to the person.
    private async Task<bool> IsSubjectAccountAsync(
        Guid personId,
        Guid user,
        CancellationToken cancellationToken
    ) => (await people.ListSubjectPersonIdsAsync(user, cancellationToken)).Contains(personId);

    private async Task<bool> AnySubjectAccountAsync(
        Guid personId,
        IEnumerable<Guid?> users,
        CancellationToken cancellationToken
    )
    {
        foreach (var user in users.OfType<Guid>().Distinct())
        {
            if (await IsSubjectAccountAsync(personId, user, cancellationToken))
                return true;
        }

        return false;
    }

    // All mutations hold the header lock, including independently versioned drafts. No draft save advances the header version.
    private async Task<PerformanceReview> LockAsync(Guid id, CancellationToken cancellationToken)
    {
        await db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM growth.performance_reviews WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {id} FOR UPDATE",
            cancellationToken
        );
        foreach (
            var entry in db
                .ChangeTracker.Entries()
                .Where(x =>
                    x.Entity is PerformanceReview r && r.Id == id
                    || x.Entity is ReviewStageRow s && s.ReviewId == id
                    || x.Entity is ReviewScopeRow scope && scope.ReviewId == id
                    || x.Entity is ReviewParticipantRow p && p.ReviewId == id
                    || x.Entity is ReviewConsolidatedFindingRow f && f.ReviewId == id
                    || x.Entity is ReviewDraftFindingRow
                )
                .ToArray()
        )
            entry.State = EntityState.Detached;
        return await db.PerformanceReviews.SingleOrDefaultAsync(x => x.Id == id, cancellationToken)
            ?? throw new GrowthNotFoundException();
    }

    public async Task<PerformanceReviewDetail> GetAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var row = await RequiredAsync(id, cancellationToken);
        return await DetailAsync(row, await AdmitAsync(row, cancellationToken), cancellationToken);
    }

    public async Task<PagedResult<PerformanceReviewSummary>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var (user, _) = await ActorAsync(cancellationToken);
        var granted = await permissions.ListMineAsync(cancellationToken);
        var ownPersonId = (await people.FindByUserAsync(user, cancellationToken))?.Id;
        var subjectPersonIds = (
            await people.ListSubjectPersonIdsAsync(user, cancellationToken)
        ).ToArray();
        var manageOwn = granted.Contains(GrowthPermissions.ManageOwnRoadmap);
        var prepare = granted.Contains(PerformanceReviewPermissions.Prepare);
        var contribute = granted.Contains(PerformanceReviewPermissions.Contribute);
        var consolidate = granted.Contains(PerformanceReviewPermissions.Consolidate);
        var approve = granted.Contains(PerformanceReviewPermissions.Approve);
        var returns = granted.Contains(PerformanceReviewPermissions.ReturnStage);
        var cancel = granted.Contains(PerformanceReviewPermissions.Cancel);
        var hrPersonIds =
            prepare || returns || cancel
                ? (
                    await responsibilities.ListResponsiblePersonIdsAsync(user, cancellationToken)
                ).ToArray()
                : [];

        // Match detail admission before counting/paging; private assessment graphs are never list inputs.
        var query = db
            .PerformanceReviews.AsNoTracking()
            .IgnoreAutoIncludes()
            .Where(row => !row.EmployeePreparationPrivate || row.PersonId != ownPersonId)
            .Where(row =>
                manageOwn && row.PersonId == ownPersonId
                || (prepare || cancel) && hrPersonIds.Contains(row.PersonId)
                || !subjectPersonIds.Contains(row.PersonId)
                    && (
                        returns
                            && (
                                row.CoordinatorUserIds.Contains(user)
                                || row.ConsolidatorUserId == user
                                || hrPersonIds.Contains(row.PersonId)
                            )
                        || consolidate && row.ConsolidatorUserId == user
                        || approve && row.ApproverUserId == user
                        || contribute
                            && row.Participants.Any(participant =>
                                participant.IsActive
                                && participant.UserId == user
                                && (
                                    row.State == PerformanceReviewState.Draft
                                    || !participant.IsSelfAssessment
                                )
                            )
                    )
            );
        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(row => row.CreatedAt)
            .ThenByDescending(row => row.Id)
            .Skip(page.Offset)
            .Take(page.PageSize)
            .Select(row => new PerformanceReviewSummary(
                row.Id,
                row.Title,
                new ReviewSubject(row.PersonId, row.PersonSlug, row.PersonName),
                row.State,
                row.Stages.Where(stage => stage.Position == row.ActiveStage)
                    .Select(stage => stage.Name)
                    .SingleOrDefault(),
                row.Participants.Count(participant =>
                    participant.IsActive
                    && participant.Required
                    && (participant.SubmissionId == null || participant.NeedsRevision)
                ),
                row.ClosedAt
            ))
            .ToArrayAsync(cancellationToken);
        return new(rows, page.PageIndex, page.PageSize, total);
    }

    public async Task<IReadOnlyList<ReviewSubject>> SubjectsAsync(
        CancellationToken cancellationToken
    )
    {
        var (actor, _) = await ActorAsync(cancellationToken);
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        var result = new List<ReviewSubject>();
        foreach (var person in await people.ListAsync(cancellationToken))
            if (
                person.IsAvailable
                && person.UserId != actor
                && await responsibilities.IsResponsibleHrAsync(person.Id, actor, cancellationToken)
            )
                result.Add(new(person.Id, person.Slug, person.DisplayName));
        return result;
    }

    public async Task<IReadOnlyList<ReviewPerson>> CandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        if (
            !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        return (await members.ListActiveAsync(cancellationToken))
            .Select(x => new ReviewPerson(x.UserId, x.DisplayName))
            .ToArray();
    }

    public async Task<PerformanceReviewDetail> CreateAsync(
        CreatePerformanceReview request,
        CancellationToken cancellationToken
    )
    {
        var (user, name) = await ActorAsync(cancellationToken);
        var person = await GetPreparationSubjectAsync(request.PersonSlug, user, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        await LockReviewPersonAsync(person.Id, cancellationToken);
        var row = await StagePreparationAsync(
            Guid.CreateVersion7(clock.GetUtcNow()),
            person,
            user,
            name,
            cancellationToken
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return await DetailAsync(row, await AdmitAsync(row, cancellationToken), cancellationToken);
    }

    private async Task<PerformanceReview> StagePreparationAsync(
        Guid id,
        PersonnelDirectoryEntry person,
        Guid user,
        string name,
        CancellationToken cancellationToken
    )
    {
        var row = await CreateReviewHeaderAsync(id, person, cancellationToken);
        if (person.UserId is { } employeeUser)
        {
            row.Stages.Add(
                new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    Key = "self",
                    Name = "Self-assessment",
                    Position = 0,
                }
            );
            row.Participants.Add(
                new()
                {
                    OrganizationId = row.OrganizationId,
                    ReviewId = row.Id,
                    Id = Guid.CreateVersion7(clock.GetUtcNow()),
                    StageKey = "self",
                    UserId = employeeUser,
                    Name = person.DisplayName,
                    Required = true,
                    IsSelfAssessment = true,
                }
            );
        }

        row.Stages.Add(
            new()
            {
                OrganizationId = row.OrganizationId,
                ReviewId = row.Id,
                Key = "assessors",
                Name = "Assessors",
                Position = row.Stages.Count,
            }
        );
        db.PerformanceReviews.Add(row);
        StageEvent(row, user, name, "review.prepared", "");
        return row;
    }

    private async Task<PersonnelDirectoryEntry> GetPreparationSubjectAsync(
        string personSlug,
        Guid user,
        CancellationToken cancellationToken
    )
    {
        var person = (await people.ListAsync(cancellationToken)).SingleOrDefault(x =>
            x.Slug == personSlug && x.IsAvailable
        ) ?? throw new GrowthNotFoundException();
        if (
            person.UserId == user
            || !await responsibilities.IsResponsibleHrAsync(person.Id, user, cancellationToken)
            || !await permissions.IsAllowedAsync(
                PerformanceReviewPermissions.Prepare,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
        return person;
    }

    private async Task<PerformanceReview> CreateReviewHeaderAsync(
        Guid id,
        PersonnelDirectoryEntry person,
        CancellationToken cancellationToken
    )
    {
        var row = new PerformanceReview
        {
            OrganizationId = db.RequiredOrganization,
            Id = id,
            PersonId = person.Id,
            PersonSlug = person.Slug,
            PersonName = person.DisplayName,
            Title = $"Performance review · {person.DisplayName}",
            CreatedAt = clock.GetUtcNow(),
        };
        var assignedProfiles = await personProfiles.CurrentAsync(
            person.Id,
            DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime),
            cancellationToken
        );
        if (assignedProfiles.Count == 1)
            row.CurrentProfile = JsonSerializer.SerializeToDocument(
                new JobProfileReference(
                    assignedProfiles[0].Profile.Slug,
                    assignedProfiles[0].Profile.Revision,
                    assignedProfiles[0].Profile.Name
                )
            );
        return row;
    }

    private static ReviewSubject Subject(PerformanceReview row) =>
        new(row.PersonId, row.PersonSlug, row.PersonName);

    private static ReviewPreparation Preparation(PerformanceReview row) =>
        new(
            row.Title,
            row.Reason,
            row.IsPartial,
            row.DueOn,
            row.CurrentProfile?.Deserialize<JobProfileReference>(),
            row.TargetProfile?.Deserialize<JobProfileReference>(),
            row.ConsolidatorUserId,
            row.ApproverUserId,
            row.CoordinatorUserIds.ToArray(),
            row.Stages.OrderBy(x => x.Position)
                .Select(s => new ReviewStageSetup(
                    s.Key,
                    s.Name,
                    row.Participants.Where(x => x.StageKey == s.Key && x.IsActive)
                        .Select(x => new ReviewParticipantSetup(x.UserId, x.Required))
                        .ToArray()
                ))
                .ToArray(),
            row.Skills.Select(x => new ReviewSkillSelection(
                    x.SkillSlug,
                    x.Revision,
                    x.TargetLevelKey,
                    x.PointKeys.ToArray()
                ))
                .ToArray()
        );

    private async Task<PerformanceReviewDetail> DetailAsync(
        PerformanceReview row,
        Admission access,
        CancellationToken cancellationToken
    )
    {
        var closed = row.State == PerformanceReviewState.Closed;
        bool Visible(ReviewParticipantRow p) =>
            p.UserId == access.UserId
            || (
                (!access.Employee || closed)
                && (closed || row.Stages.Single(s => s.Key == p.StageKey).WasDisclosed)
            );
        var contributions = new List<ReviewContribution>();
        var submissions = await (
            from submission in db.ReviewSubmissions.AsNoTracking()
            join participant in db.ReviewParticipants.AsNoTracking().IgnoreAutoIncludes()
                on submission.ParticipantId equals participant.Id
            join stage in db.Set<ReviewStageRow>().AsNoTracking()
                on new { participant.ReviewId, Key = participant.StageKey } equals new
                {
                    stage.ReviewId,
                    stage.Key,
                }
            where
                submission.ReviewId == row.Id
                && (
                    submission.UserId == access.UserId
                    || (
                        (!access.Employee || closed)
                        && (closed || stage.DisclosedSubmissionIds.Contains(submission.Id))
                    )
                )
            orderby submission.SubmittedAt, submission.Id
            select submission
        ).ToArrayAsync(cancellationToken);
        contributions.AddRange(
            submissions.Select(x => new ReviewContribution(
                x.ParticipantId,
                x.Version,
                x.Content.Deserialize<ReviewContributionContent>()!,
                x.SubmittedAt,
                x.AfterDisclosure,
                x.Scope.Deserialize<ReviewSkillScope[]>()!
            ))
        );
        foreach (var p in row.Participants.Where(x => x.IsActive && x.UserId == access.UserId))
            contributions.Add(
                new(
                    p.Id,
                    p.Version,
                    p.Content(),
                    null,
                    p.AfterDisclosure,
                    row.Skills.Select(x => x.ToDetail()).ToArray()
                )
            );
        var canSeeCombined =
            closed
            || (
                !access.Employee
                && (access.Consolidate || access.Approve)
                && row.State
                    is PerformanceReviewState.Consolidating
                        or PerformanceReviewState.AwaitingApproval
            );
        var sources = await db
            .ReviewSources.AsNoTracking()
            .Where(x => x.ReviewId == row.Id)
            .OrderBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        var events = await db
            .ReviewEvents.AsNoTracking()
            .Where(x => x.ReviewId == row.Id)
            .OrderBy(x => x.OccurredAt)
            .ThenBy(x => x.Id)
            .ToArrayAsync(cancellationToken);
        var assignedPeople = new List<ReviewPerson>();
        foreach (
            var id in row
                .CoordinatorUserIds.Concat(
                    new[] { row.ConsolidatorUserId, row.ApproverUserId }.OfType<Guid>()
                )
                .Distinct()
        )
        {
            var member = await members.FindAsync(id, cancellationToken);
            if (member is not null)
                assignedPeople.Add(new(id, member.DisplayName));
        }

        var detail = new PerformanceReviewDetail(
            row.Id,
            row.Version,
            Subject(row),
            row.State,
            Preparation(row),
            row.Skills.Select(x => x.ToDetail()).ToArray(),
            row.Stages.OrderBy(x => x.Position)
                .Select(s => new ReviewStageProgress(
                    s.Key,
                    s.Name,
                    s.Position,
                    s.IsClosed,
                    row.Participants.Count(x =>
                        x.IsActive
                        && x.StageKey == s.Key
                        && x.Required
                        && (x.SubmissionId == null || x.NeedsRevision)
                    )
                ))
                .ToArray(),
            row.Participants.Select(x => new ReviewParticipant(
                    x.Id,
                    x.StageKey,
                    new(x.UserId, x.Name),
                    x.Required,
                    x.IsActive,
                    x.UserId == access.UserId ? x.Version : 0,
                    x.SubmissionId != null,
                    x.NeedsRevision,
                    x.AfterDisclosure,
                    Visible(x) ? x.RequestedSkills.ToArray() : [],
                    x.IsSelfAssessment,
                    OwnsContribution(x, access)
                        && IsPendingContribution(
                            row,
                            x,
                            row.Stages.Single(s => s.Key == x.StageKey)
                        )
                ))
                .ToArray(),
            contributions,
            canSeeCombined
                ? new(
                    row.ConsolidationVersion,
                    new(row.Findings.Select(x => x.ToDetail()).ToArray(), row.OverallConclusion),
                    row.ConsolidationInputStamp,
                    row.ConsolidationVersion > 0 && row.ConsolidationInputStamp != InputStamp(row)
                )
                : null,
            sources.Select(x => x.Content.Deserialize<ReviewSource>()!).ToArray(),
            events
                .Select(x => new ReviewProcessEntry(
                    x.Id,
                    x.OccurredAt,
                    new(x.ActorUserId, x.ActorName),
                    x.Action,
                    closed
                    || x.ActorUserId == access.UserId
                    || (!access.Employee && access.Return)
                    || row.Participants.Any(p =>
                        p.UserId == access.UserId && x.ParticipantIds.Contains(p.Id)
                    )
                    || (x.Action == "review.consolidation-returned" && access.Consolidate)
                        ? x.Reason
                        : "",
                    x.ParticipantIds.Where(id =>
                            !access.Employee
                            || closed
                            || row.Participants.Any(p => p.Id == id && p.UserId == access.UserId)
                        )
                        .ToArray(),
                    x.SkillSlugs
                ))
                .ToArray(),
            assignedPeople,
            access.Prepare && row.State == PerformanceReviewState.Draft,
            access.Contribute && row.State == PerformanceReviewState.Assessing,
            access.Consolidate && row.State == PerformanceReviewState.Consolidating,
            access.Approve && row.State == PerformanceReviewState.AwaitingApproval,
            access.Return
                && row.State
                    is not (
                        PerformanceReviewState.Draft
                        or PerformanceReviewState.Closed
                        or PerformanceReviewState.Cancelled
                    ),
            access.Cancel
                && row.State
                    is not (PerformanceReviewState.Closed or PerformanceReviewState.Cancelled),
            access.Prepare
                && row.State
                    is not (PerformanceReviewState.Closed or PerformanceReviewState.Cancelled),
            row.State is not (PerformanceReviewState.Closed or PerformanceReviewState.Cancelled)
                && (
                    access.Employee
                    || access.Contribute
                    || access.Prepare
                    || access.Consolidate
                    || access.Return
                )
                && await permissions.IsAllowedAsync(
                    PerformanceReviewPermissions.IncludeSources,
                    cancellationToken
                ),
            row.ClosedAt,
            row.ExperiencePolicy?.Deserialize<ExperiencePolicy>(),
            canSeeCombined
                ? CalculateExperience(
                    row,
                    sources.Select(x => x.Content.Deserialize<ReviewSource>()!).ToArray()
                )
                : []
        );
        return detail with
        {
            CanViewMeetingAttendees = access.Prepare,
            CoverageReports = await CoverageReportsAsync(
                detail,
                access.UserId,
                canSeeCombined,
                cancellationToken
            ),
        };
    }

    private DateTimeOffset StageEvent(
        PerformanceReview row,
        Guid actor,
        string name,
        string action,
        string reason,
        IReadOnlyList<Guid>? participantIds = null,
        IReadOnlyList<string>? skillSlugs = null
    )
    {
        var occurredAt = clock.GetUtcNow();
        db.ReviewEvents.Add(
            new()
            {
                OrganizationId = row.OrganizationId,
                Id = Guid.CreateVersion7(occurredAt),
                ReviewId = row.Id,
                OccurredAt = occurredAt,
                ActorUserId = actor,
                ActorName = name,
                Action = action,
                Reason = reason,
                ParticipantIds = participantIds?.ToArray() ?? [],
                SkillSlugs = skillSlugs?.ToArray() ?? [],
            }
        );
        audit.Stage(
            "performance-review",
            row.Id,
            row.Version,
            action,
            new
            {
                row.Version,
                row.State,
                Reason = reason,
                ParticipantIds = participantIds?.ToArray() ?? [],
                SkillSlugs = skillSlugs?.ToArray() ?? [],
            }
        );
        return occurredAt;
    }

    private void StageEvent(
        PerformanceReview row,
        Admission access,
        string action,
        string reason = ""
    ) => StageEvent(row, access.UserId, access.Name, action, reason);

    private static string InputStamp(PerformanceReview row) =>
        Convert.ToHexStringLower(
            SHA256.HashData(
                Encoding.UTF8.GetBytes(
                    row.SourceVersion
                        + ":"
                        + string.Join(
                            "|",
                            row.Participants.Where(x => x.IsActive)
                                .OrderBy(x => x.Id)
                                .Select(x =>
                                    $"{x.Id}:{x.SubmissionId}:{x.NeedsRevision}:{x.IsActive}"
                                )
                        )
                )
            )
        );

    private async Task<PerformanceReviewDetail> PersistAsync(
        PerformanceReview row,
        Admission access,
        string action,
        string reason,
        CancellationToken cancellationToken,
        IReadOnlyList<Guid>? participantIds = null,
        IReadOnlyList<string>? skillSlugs = null
    )
    {
        var occurredAt = StageEvent(
            row,
            access.UserId,
            access.Name,
            action,
            reason,
            participantIds,
            skillSlugs
        );
        if (row.State == PerformanceReviewState.Assessing)
        {
            var stage = row.Stages.Single(x => x.Position == row.ActiveStage);
            foreach (
                var participant in row.Participants.Where(x =>
                    x.ActionabilityPending
                    && x.StageKey == stage.Key
                    && IsPendingContribution(row, x, stage)
                )
            )
            {
                participant.ActionableAt = occurredAt;
                participant.ActionabilityPending = false;
            }
        }

        await db.SaveChangesAsync(cancellationToken);
        return await DetailAsync(row, access, cancellationToken);
    }

    public async Task<IReadOnlyList<ConfirmedSkillLevel>> ListAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        await ActorAsync(cancellationToken);
        var outcomes = await db
            .ReviewLevelOutcomes.AsNoTracking()
            .Where(x => x.PersonId == personId)
            .OrderByDescending(x => x.ConfirmedAt)
            .ThenByDescending(x => x.ReviewId)
            .ToArrayAsync(cancellationToken);
        var native = outcomes
            .DistinctBy(x => x.SkillSlug)
            .Select(x => new ConfirmedSkillLevel(
                x.SkillSlug,
                x.SkillName,
                x.Revision,
                x.LevelKey,
                x.LevelLabel,
                x.IsWithdrawn,
                x.ConfirmedAt,
                x.ReviewId
            ))
            .ToArray();
        var nativeSkills = native.Select(x => x.SkillSlug).ToArray();
        var historical = await db
            .HistoricalBaselines.AsNoTracking()
            .Where(x =>
                x.PersonId == personId
                && x.ConfirmedAt != null
                && !nativeSkills.Contains(x.SkillSlug!)
            )
            .OrderByDescending(x => x.AssessedOn)
            .ThenByDescending(x => x.ConfirmedAt)
            .ThenByDescending(x => x.Id)
            .Select(x => new ConfirmedSkillLevel(
                x.SkillSlug!,
                x.SkillName!,
                x.Revision!.Value,
                x.LevelKey,
                x.LevelLabel,
                false,
                x.ConfirmedAt!.Value,
                null,
                new(x.SourceName, x.AssessedOn, x.SourceRating, x.ConfirmedByName!)
            ))
            .ToArrayAsync(cancellationToken);

        return native
            .Concat(historical.DistinctBy(x => x.SkillSlug))
            .OrderBy(x => x.SkillName)
            .ToArray();
    }
}
