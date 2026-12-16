using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects.ExpertRequests;

internal sealed partial class ExpertRequestOperations
{
    public async Task<ExpertRequestDetail> PublishAsync(
        PublishExpertOpportunity request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        await expertPublishing.EnsureAvailableAsync(cancellationToken);
        var requester = UserId();
        var member = await members.FindAsync(requester, cancellationToken);
        if (member is not { IsActive: true })
            throw new AccessDeniedException();

        var audience = request.PersonIds?.Distinct().ToArray();
        if (
            audience is null
            || !Enum.IsDefined(request.Audience)
            || (request.Audience == ExpertOpportunityAudience.Organization)
                != (audience.Length == 0)
        )
            throw new ProjectValidationException("projects.experts.audience-invalid");

        if (audience.Length > 0)
        {
            var eligible = (await EligiblePeopleAsync(cancellationToken))
                .Select(person => person.Id)
                .ToHashSet();
            if (!audience.All(eligible.Contains))
                throw new ProjectValidationException("projects.experts.person-unavailable");
        }

        var today = await OpportunityTodayAsync(cancellationToken);
        var item = ExpertRequest.Publish(
            db.OrganizationId,
            requester,
            member.DisplayName,
            request,
            audience,
            today
        );
        db.ExpertRequests.Add(item);
        await RecordChangeAsync(
            "projects.expert-opportunity.published",
            item.Id,
            new
            {
                item.Window.StartsOn,
                item.Window.EndsOn,
                item.InterestDeadline,
                Audience = request.Audience,
                People = audience,
            },
            cancellationToken
        );
        return Detail(item, today);
    }

    public async Task<IReadOnlyList<EmployeeExpertOpportunity>> BrowseAsync(
        CancellationToken cancellationToken
    )
    {
        var user = UserId();
        var person = await people.FindByUserAsync(user, cancellationToken);
        if (person is null)
            return [];

        var today = await OpportunityTodayAsync(cancellationToken);
        var items = await EmployeeOpportunities(person.Id, user)
            .AsNoTracking()
            .Where(item =>
                (!item.IsCancelled && !item.OpportunityClosed && item.InterestDeadline >= today)
                || item.Responses.Any(response =>
                    response.PersonId == person.Id && response.UserId == user
                )
            )
            .OrderBy(item => item.InterestDeadline)
            .ThenBy(item => item.Id)
            .ToArrayAsync(cancellationToken);
        return items.Select(item => EmployeeDetail(item, person.Id, user, today)).ToArray();
    }

    public async Task<EmployeeExpertOpportunity> ExpressInterestAsync(
        Guid id,
        ExpressExpertInterest request,
        CancellationToken cancellationToken
    )
    {
        var (item, person, user) = await LoadEmployeeOpportunityAsync(id, cancellationToken);
        var today = await OpportunityTodayAsync(cancellationToken);
        item.ExpressInterest(person, request.Note, today);
        try
        {
            await RecordChangeAsync(
                "projects.expert-opportunity.interest-expressed",
                id,
                new { PersonId = person.Id },
                cancellationToken
            );
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: ExpertInterestConfiguration.UniquePersonIndex,
                    }
            )
        {
            throw new ExpertRequestConflictException();
        }

        return EmployeeDetail(item, person.Id, user, today);
    }

    public async Task<EmployeeExpertOpportunity> WithdrawInterestAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var (item, person, user) = await LoadEmployeeOpportunityAsync(id, cancellationToken);
        var response = FindOwnInterest(item, person.Id, user)
            ?? throw new ProjectNotFoundException();
        item.WithdrawInterest(response);
        await RecordChangeAsync(
            "projects.expert-opportunity.interest-withdrawn",
            id,
            new { ResponseId = response.Id },
            cancellationToken
        );
        return EmployeeDetail(
            item,
            person.Id,
            user,
            await OpportunityTodayAsync(cancellationToken)
        );
    }

    public async Task<ExpertRequestDetail> SelectAsync(
        Guid id,
        Guid interestId,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var item = await LoadOwnedAsync(id, cancellationToken);
        var response = item.Responses.SingleOrDefault(response => response.Id == interestId)
            ?? throw new ProjectNotFoundException();
        var person = await people.FindByUserAsync(response.UserId, cancellationToken);
        if (person?.Id != response.PersonId)
            throw new ProjectValidationException("projects.experts.person-unavailable");

        var now = clock.GetUtcNow();
        item.SelectInterested(response, now);
        await EnsureInvitationBudgetAsync(1, now, cancellationToken);
        await RecordChangeAsync(
            "projects.expert-opportunity.participant-selected",
            id,
            new { ResponseId = response.Id },
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);

        return Detail(item, await OpportunityTodayAsync(cancellationToken));
    }

    public async Task<ExpertRequestDetail> CloseAsync(Guid id, CancellationToken cancellationToken)
    {
        var item = await LoadOwnedAsync(id, cancellationToken);
        item.CloseOpportunity();
        await RecordChangeAsync(
            "projects.expert-opportunity.closed",
            id,
            new { },
            cancellationToken
        );
        return Detail(item, await OpportunityTodayAsync(cancellationToken));
    }

    private IQueryable<ExpertRequest> EmployeeOpportunities(Guid personId, Guid user) =>
        db
            .ExpertRequests.Where(item =>
                item.InterestDeadline != null
                && item.RequesterUserId != user
                && (
                    item.OpportunityAudiencePersonIds.Length == 0
                    || item.OpportunityAudiencePersonIds.Contains(personId)
                )
            )
            .Include(item =>
                item.Responses.Where(response =>
                    response.PersonId == personId && response.UserId == user
                )
            );

    private async Task<(
        ExpertRequest Item,
        PersonnelDirectoryEntry Person,
        Guid User
    )> LoadEmployeeOpportunityAsync(Guid id, CancellationToken cancellationToken)
    {
        var user = UserId();
        var person = await people.FindByUserAsync(user, cancellationToken)
            ?? throw new ProjectNotFoundException();
        var item = await EmployeeOpportunities(person.Id, user)
            .SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
            ?? throw new ProjectNotFoundException();
        return (item, person, user);
    }

    private async Task<DateOnly> OpportunityTodayAsync(CancellationToken cancellationToken)
    {
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        return DateOnly.FromDateTime(
            TimeZoneInfo
                .ConvertTimeBySystemTimeZoneId(clock.GetUtcNow(), calendar.TimeZoneId)
                .DateTime
        );
    }

    private static ExpertInterest? FindOwnInterest(ExpertRequest item, Guid personId, Guid user) =>
        item.Responses.SingleOrDefault(response =>
            response.PersonId == personId && response.UserId == user
        );

    private static EmployeeExpertOpportunity EmployeeDetail(
        ExpertRequest item,
        Guid personId,
        Guid user,
        DateOnly today
    )
    {
        var response = FindOwnInterest(item, personId, user);
        return new(
            item.Id,
            item.Title,
            item.Description,
            item.RequesterName,
            item.Window.StartsOn,
            item.Window.EndsOn!.Value,
            item.InterestDeadline!.Value,
            item.GetCriteria(),
            item.GetExpectedEffort(),
            item.IsTakingInterest(today),
            response?.Status,
            response?.Note
        );
    }

    private static ExpertOpportunityReview? OpportunityReview(ExpertRequest item) =>
        item.InterestDeadline is { } deadline
            ? new(
                deadline,
                item.OpportunityAudiencePersonIds.Length == 0
                    ? ExpertOpportunityAudience.Organization
                    : ExpertOpportunityAudience.SelectedPeople,
                item.OpportunityAudiencePersonIds.Length,
                item.OpportunityClosed || item.IsCancelled,
                item.Responses.OrderBy(
                        response => response.DisplayName,
                        StringComparer.OrdinalIgnoreCase
                    )
                    .ThenBy(response => response.Id)
                    .Select(response => new ExpertInterestSummary(
                        response.Id,
                        response.PersonId,
                        response.DisplayName,
                        response.Note,
                        response.Status
                    ))
                    .ToArray()
            )
            : null;
}
