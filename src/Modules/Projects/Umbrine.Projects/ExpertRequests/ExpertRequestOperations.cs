using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IActorContextAccessor actors,
    IOrganizationMemberDirectory members,
    IPersonnelDirectory people,
    IPersonnelAbsences absences,
    IProfessionalExpertiseDirectory expertise,
    ITechnologyExperienceDirectory technology,
    ProjectAssignmentOperations assignments,
    ProjectHistory history,
    IOrganizationAccess organizations,
    IExpertPublishingAccess expertPublishing,
    IOptions<ExpertRequestLimits> limits,
    TimeProvider clock
) : IExpertRequests, IExpertInvitations, IExpertOpportunities
{
    public async Task<IReadOnlyList<ExpertCandidate>> FindCandidatesAsync(
        string search,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var term = search.Trim();
        if (term.Length is < 2 or > 200)
            throw new ProjectValidationException("projects.experts.search-invalid");

        var eligible = await EligiblePeopleAsync(cancellationToken);
        var matches = (
            await expertise.SearchAsync(
                term,
                eligible.Select(person => person.Id).ToArray(),
                cancellationToken
            )
        ).ToLookup(match => match.PersonId);
        return eligible
            .Where(person =>
                matches.Contains(person.Id)
                || person.DisplayName.Contains(term, StringComparison.OrdinalIgnoreCase)
            )
            .Select(person => new ExpertCandidate(
                person.Id,
                person.DisplayName,
                person.Slug,
                matches[person.Id]
                    .Select(match => new ExpertSkillMatch(
                        match.SkillName,
                        match.ConfirmedLevel,
                        match.ConfirmedActiveMonths
                    ))
                    .OrderBy(match => match.SkillName, StringComparer.OrdinalIgnoreCase)
                    .ToArray()
            ))
            .OrderBy(candidate => candidate.DisplayName, StringComparer.OrdinalIgnoreCase)
            .ThenBy(candidate => candidate.PersonId)
            .ToArray();
    }

    public async Task<IReadOnlyList<ExpertRequestSummary>> ListAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var requester = UserId();
        return await db
            .ExpertRequests.AsNoTracking()
            .Where(item => item.RequesterUserId == requester)
            .OrderByDescending(item => item.Id)
            .Select(item => new ExpertRequestSummary(
                item.Id,
                item.Title,
                item.Window.StartsOn,
                item.Window.EndsOn!.Value,
                item.IsCancelled,
                item.InterestDeadline != null,
                item.OpportunityClosed
            ))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<ExpertRequestDetail> GetRequestAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var item = await LoadOwnedAsync(id, cancellationToken);
        return Detail(item, await OpportunityTodayAsync(cancellationToken));
    }

    public async Task<ExpertRequestDetail> SendAsync(
        SendExpertRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        if (request.PersonIds is not { Count: > 0 })
            throw new ProjectValidationException("projects.experts.people-required");

        var requester = UserId();
        var member = await members.FindAsync(requester, cancellationToken);
        if (member is not { IsActive: true })
            throw new AccessDeniedException();

        var ids = request.PersonIds.ToHashSet();
        var selected = (await EligiblePeopleAsync(cancellationToken))
            .Where(person => ids.Contains(person.Id))
            .ToArray();
        if (ids.Count != selected.Length)
            throw new ProjectValidationException("projects.experts.person-unavailable");

        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var now = clock.GetUtcNow();
        var item = ExpertRequest.Send(
            db.OrganizationId,
            requester,
            member.DisplayName,
            request,
            selected,
            now
        );
        await EnsureInvitationBudgetAsync(item.Invitations.Count, now, cancellationToken);
        db.ExpertRequests.Add(item);
        await RecordChangeAsync(
            "projects.expert-request.sent",
            item.Id,
            new
            {
                item.Window.StartsOn,
                item.Window.EndsOn,
                Criteria = item.GetCriteria(),
                ExpectedEffort = item.GetExpectedEffort(),
                People = selected.Select(person => person.Id).ToArray(),
            },
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);

        return Detail(item, await OpportunityTodayAsync(cancellationToken));
    }

    public async Task<ExpertRequestDetail> CancelAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await LoadOwnedAsync(id, cancellationToken);
        if (item.Cancel())
            await RecordChangeAsync(
                "projects.expert-request.cancelled",
                id,
                new { },
                cancellationToken
            );

        return Detail(item, await OpportunityTodayAsync(cancellationToken));
    }

    public async Task<ProjectAssignment> AssignAsync(
        Guid id,
        Guid invitationId,
        AssignExpertToProject request,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var item = await LoadOwnedAsync(id, cancellationToken);
        item.EnsureOpen();
        var invitation = item.GetInvitation(invitationId);
        if (
            invitation.Status != ExpertInvitationStatus.Accepted
            || invitation.AssignmentId.HasValue
        )
            throw new ExpertRequestConflictException();

        var person = await people.FindByUserAsync(invitation.UserId, cancellationToken);
        if (person?.Id != invitation.PersonId)
            throw new ProjectValidationException("projects.experts.person-unavailable");

        var result = await assignments.StageAssignmentAsync(
            request.ProjectId,
            new CreateProjectAssignment(
                invitation.PersonId,
                item.Title,
                item.Window.StartsOn,
                item.Window.EndsOn
            ),
            cancellationToken
        );
        item.LinkAssignment(invitation, result.Id);
        await RecordChangeAsync(
            "projects.expert-request.assignment-created",
            id,
            new { InvitationId = invitationId, Assignment = result },
            cancellationToken
        );

        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    private async Task<ExpertRequest> LoadOwnedAsync(Guid id, CancellationToken cancellationToken)
    {
        await EnsureCanManageAsync(cancellationToken);
        var user = UserId();
        return await db
            .ExpertRequests.Include(item => item.Invitations)
            .Include(item => item.Responses)
            .AsSplitQuery()
            .SingleOrDefaultAsync(
                item => item.Id == id && item.RequesterUserId == user,
                cancellationToken
            )
            ?? throw new ProjectNotFoundException();
    }

    /// <summary>
    /// Refuses invitations that would exceed the organization's budget for the current UTC day.
    /// Callers hold the participation lock, so concurrent writers count each other's invitations.
    /// </summary>
    private async Task EnsureInvitationBudgetAsync(
        int adding,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var dayStart = new DateTimeOffset(now.UtcDateTime.Date, TimeSpan.Zero);
        var dayEnd = dayStart.AddDays(1);
        var sentToday = await db.ExpertInvitations.CountAsync(
            invitation => invitation.SentAt >= dayStart && invitation.SentAt < dayEnd,
            cancellationToken
        );
        if (sentToday + adding > limits.Value.InvitationsPerOrganizationPerDay)
            throw new ProjectLimitExceededException("projects.experts.daily-limit");
    }

    private async Task<PersonnelDirectoryEntry[]> EligiblePeopleAsync(
        CancellationToken cancellationToken
    )
    {
        var requester = UserId();
        return (await people.ListAsync(cancellationToken))
            .Where(person => person.IsAvailable && person.UserId is { } user && user != requester)
            .ToArray();
    }

    private async Task EnsureCanManageAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageExpertRequests,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private Guid UserId() =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    private async Task RecordChangeAsync<T>(
        string action,
        Guid requestId,
        T details,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await history.SaveAsync(
                action,
                "expert-request",
                requestId,
                details,
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new ExpertRequestConflictException();
        }
    }

    /// <summary>Lists a request's invitations without unanswered ones whose request window has ended.</summary>
    private static ExpertRequestDetail Detail(ExpertRequest item, DateOnly today) =>
        new(
            item.Id,
            item.Title,
            item.Description,
            item.Window.StartsOn,
            item.Window.EndsOn!.Value,
            item.IsCancelled,
            item.Invitations.Where(invitation => !item.IsExpired(invitation, today))
                .OrderBy(invitation => invitation.DisplayName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(invitation => invitation.Id)
                .Select(invitation => new ExpertInvitationSummary(
                    invitation.Id,
                    invitation.DisplayName,
                    invitation.Status,
                    invitation.AssignmentId
                ))
                .ToArray(),
            item.GetCriteria(),
            item.GetExpectedEffort(),
            OpportunityReview(item)
        );
}
