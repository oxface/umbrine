using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Projects.Assignments;
using Umbrine.Projects.Contracts;
using Umbrine.Projects.Persistence;
using Umbrine.TimeReporting.Contracts;

namespace Umbrine.Projects.AssignmentRequests;

internal sealed class ProjectAssignmentRequestOperations(
    ProjectsDbContext db,
    IBusinessPermissions permissions,
    IPersonnelDirectory personnel,
    IOrganizationAccess organizations,
    IOpenReportingMonths openMonths,
    IOptions<AssignmentRequestLimits> limits,
    IActorContextAccessor actors,
    TimeProvider clock,
    ProjectAssignmentOperations assignments,
    ProjectHistory history
) : IProjectAssignmentRequests
{
    private const string AlreadyPending = "projects.assignment-request.already-pending";
    private const string DateOutOfRange = "projects.assignment-request.date-out-of-range";
    private const string TooManyPending = "projects.assignment-request.too-many-pending";

    public async Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListMyPendingAsync(
        CancellationToken cancellationToken
    )
    {
        var person = await FindRequesterAsync(cancellationToken);
        if (person is null)
            return [];

        // The pending cap per person bounds this read; decided requests are paged as history.
        return await ListAsync(
            db.AssignmentRequests.Where(item =>
                item.PersonId == person.Id && item.Status == AssignmentRequestStatus.Pending
            ),
            cancellationToken
        );
    }

    public async Task<PagedResult<ProjectAssignmentRequestItem>> ListMyHistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        var offset = page.Offset;
        var person = await FindRequesterAsync(cancellationToken);
        if (person is null)
            return new([], page.PageIndex, page.PageSize, 0);

        return await ListHistoryPageAsync(
            db.AssignmentRequests.Where(item => item.PersonId == person.Id),
            page,
            offset,
            cancellationToken
        );
    }

    public async Task<ProjectAssignmentRequestItem> RequestAsync(
        RequestProjectAssignment request,
        CancellationToken cancellationToken
    )
    {
        var person = await FindRequesterAsync(cancellationToken)
            ?? throw new AccessDeniedException();
        var now = clock.GetUtcNow();
        var item = ProjectAssignmentRequest.Create(db.OrganizationId, person.Id, request, now);

        // The participation lock serializes the person's checks with concurrent requests.
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        await EnsureWorkDateInWindowAsync(person, item.WorkDate, now, cancellationToken);
        var pending = db.AssignmentRequests.Where(existing =>
            existing.PersonId == item.PersonId && existing.Status == AssignmentRequestStatus.Pending
        );
        if (
            await pending.AnyAsync(
                existing => existing.WorkDate == item.WorkDate,
                cancellationToken
            )
        )
            throw new ProjectValidationException(AlreadyPending);

        if (await pending.CountAsync(cancellationToken) >= limits.Value.MaxPendingPerPerson)
            throw new ProjectValidationException(TooManyPending);

        db.AssignmentRequests.Add(item);
        var result = await SaveAsync(
            item,
            "projects.assignment-request.created",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ProjectAssignmentRequestItem> WithdrawAsync(
        Guid id,
        CancellationToken cancellationToken
    )
    {
        var person = await FindRequesterAsync(cancellationToken)
            ?? throw new AccessDeniedException();
        var item = await LoadAsync(
            db.AssignmentRequests.Where(item => item.PersonId == person.Id),
            id,
            cancellationToken
        );
        item.Withdraw();
        return await SaveAsync(item, "projects.assignment-request.withdrawn", cancellationToken);
    }

    public async Task<IReadOnlyList<ProjectAssignmentRequestItem>> ListPendingAsync(
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        return await ListAsync(
            db.AssignmentRequests.Where(item => item.Status == AssignmentRequestStatus.Pending),
            cancellationToken
        );
    }

    public async Task<PagedResult<ProjectAssignmentRequestItem>> ListHistoryAsync(
        PageRequest page,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var offset = page.Offset;
        return await ListHistoryPageAsync(db.AssignmentRequests, page, offset, cancellationToken);
    }

    public async Task<ProjectAssignmentRequestItem> ApproveAsync(
        Guid id,
        ApproveProjectAssignmentRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        await using var transaction = await ProjectParticipationTransaction.BeginAsync(
            db,
            cancellationToken
        );
        var item = await LoadAsync(db.AssignmentRequests, id, cancellationToken);
        item.EnsurePending();
        var assignment = await assignments.StageAssignmentAsync(
            request.ProjectId,
            new(item.PersonId, request.Responsibility, item.WorkDate, item.WorkDate),
            cancellationToken
        );
        item.Assign(assignment, clock.GetUtcNow());
        history.Stage("projects.assignment.created", "assignment", assignment.Id, assignment);
        var result = await SaveAsync(
            item,
            "projects.assignment-request.assigned",
            cancellationToken
        );
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    public async Task<ProjectAssignmentRequestItem> DeclineAsync(
        Guid id,
        DeclineProjectAssignmentRequest request,
        CancellationToken cancellationToken
    )
    {
        await EnsureCanManageAsync(cancellationToken);
        var item = await LoadAsync(db.AssignmentRequests, id, cancellationToken);
        item.Decline(request.Reason, clock.GetUtcNow());
        return await SaveAsync(item, "projects.assignment-request.declined", cancellationToken);
    }

    private async Task EnsureWorkDateInWindowAsync(
        PersonnelDirectoryEntry person,
        DateOnly workDate,
        DateTimeOffset now,
        CancellationToken cancellationToken
    )
    {
        var calendar = await organizations.GetWorkingCalendarAsync(cancellationToken);
        var today = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(now, calendar.TimeZoneId).DateTime
        );
        var linkedAt = person.UserId is { } user
            ? await personnel.FindAccountLinkedAtAsync(person.Id, user, cancellationToken)
            : null;
        var linkedDate = linkedAt is { } linked
            ? DateOnly.FromDateTime(
                TimeZoneInfo.ConvertTimeBySystemTimeZoneId(linked, calendar.TimeZoneId).DateTime
            )
            : today;

        var earliest = new DateOnly(linkedDate.Year, linkedDate.Month, 1);
        var latest = DateOnly.FromDayNumber(
            (int)
                Math.Min(
                    (long)today.DayNumber + limits.Value.MaxDaysAhead,
                    DateOnly.MaxValue.DayNumber
                )
        );
        if (workDate < earliest || workDate > latest)
            throw new ProjectValidationException(DateOutOfRange);

        if (!await openMonths.IsMonthOpenAsync(person.Id, workDate, cancellationToken))
            throw new ProjectValidationException(DateOutOfRange);
    }

    private async Task EnsureCanManageAsync(CancellationToken cancellationToken)
    {
        if (
            !await permissions.IsAllowedAsync(
                ProjectPermissions.ManageAssignments,
                cancellationToken
            )
        )
            throw new AccessDeniedException();
    }

    private Task<PersonnelDirectoryEntry?> FindRequesterAsync(
        CancellationToken cancellationToken
    ) =>
        personnel.FindByUserAsync(
            Guid.Parse(actors.Current.RequireIdentifiedActor().Id!.Value),
            cancellationToken
        );

    private async Task<ProjectAssignmentRequestItem> SaveAsync(
        ProjectAssignmentRequest item,
        string action,
        CancellationToken cancellationToken
    )
    {
        var result = ToItem(item);
        try
        {
            await history.SaveAsync(
                action,
                "assignment-request",
                item.Id,
                result,
                cancellationToken
            );
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AssignmentRequestConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: ProjectAssignmentRequestConfiguration.PendingPersonDateIndex,
                    }
            )
        {
            // The partial unique index backs up the pending check serialized by the participation lock.
            throw new ProjectValidationException(AlreadyPending);
        }

        return result;
    }

    private static async Task<ProjectAssignmentRequest> LoadAsync(
        IQueryable<ProjectAssignmentRequest> requests,
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await requests.SingleOrDefaultAsync(item => item.Id == id, cancellationToken)
        ?? throw new ProjectNotFoundException();

    private static async Task<ProjectAssignmentRequestItem[]> ListAsync(
        IQueryable<ProjectAssignmentRequest> items,
        CancellationToken cancellationToken
    ) =>
        (
            await items
                .AsNoTracking()
                .OrderByDescending(item => item.RequestedAt)
                .ThenByDescending(item => item.Id)
                .ToArrayAsync(cancellationToken)
        )
            .Select(ToItem)
            .ToArray();

    // Decided requests are retained indefinitely, so history is always read one page at a time.
    private static async Task<PagedResult<ProjectAssignmentRequestItem>> ListHistoryPageAsync(
        IQueryable<ProjectAssignmentRequest> requests,
        PageRequest page,
        int offset,
        CancellationToken cancellationToken
    )
    {
        var query = requests
            .AsNoTracking()
            .Where(item => item.Status != AssignmentRequestStatus.Pending);

        var total = await query.CountAsync(cancellationToken);
        var rows = await query
            .OrderByDescending(item => item.RequestedAt)
            .ThenByDescending(item => item.Id)
            .Skip(offset)
            .Take(page.PageSize)
            .ToArrayAsync(cancellationToken);
        return new(rows.Select(ToItem).ToArray(), page.PageIndex, page.PageSize, total);
    }

    private static ProjectAssignmentRequestItem ToItem(ProjectAssignmentRequest item) =>
        new(
            item.Id,
            item.PersonId,
            item.WorkDate,
            item.Description,
            item.RequestedAt,
            item.Status,
            item.ProjectId,
            item.AssignmentId,
            item.DecisionNote
        );
}
