using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Contracts;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Absence;

internal sealed partial class PersonnelAbsences(
    PersonnelDbContext db,
    IBusinessPermissions permissions,
    IBusinessResponsibilityReadiness readiness,
    IOrganizationMemberDirectory members,
    IOrganizationAccess organizations,
    IActorContextAccessor actors,
    TimeProvider clock,
    IEnumerable<ILeaveReportingSink> leaveReporting
) : IPersonnelAbsences, ILeaveInbox
{
    private Guid UserId =>
        actors.Current.RequireIdentifiedActor() is { Kind: ActorKind.Human } actor
        && Guid.TryParseExact(actor.Id!.Value, "D", out var id)
            ? id
            : throw new AccessDeniedException();

    public async Task<IReadOnlyList<AbsenceDetail>> ListAsync(
        string personSlug,
        CancellationToken cancellationToken
    )
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var person = await GetPersonAsync(
            await GetPersonIdAsync(personSlug, cancellationToken),
            cancellationToken
        );
        if (!CanWorkFor(person, grants))
            throw new AbsenceNotFoundException();

        return await ListForPersonAsync(person.Id, cancellationToken);
    }

    private async Task<AbsenceDetail[]> ListForPersonAsync(
        Guid personId,
        CancellationToken cancellationToken
    )
    {
        var rows = await db
            .Absences.AsNoTracking()
            .Where(row => row.PersonId == personId)
            .OrderByDescending(row => row.Period.StartOn)
            .ThenBy(row => row.Id)
            .ToArrayAsync(cancellationToken);

        return rows.Select(ToDetail).ToArray();
    }

    public async Task<AbsenceDetail> GetAsync(Guid id, CancellationToken cancellationToken)
    {
        var grants = await permissions.ListMineAsync(cancellationToken);
        var row =
            await db
                .Absences.AsNoTracking()
                .SingleOrDefaultAsync(row => row.Id == id, cancellationToken)
            ?? throw new AbsenceNotFoundException();
        var person = await GetPersonAsync(row.PersonId, cancellationToken);
        var userId = UserId;
        if (
            !CanWorkFor(person, grants)
            && row.CoveringUserId != userId
            && !(row.IsApprover(userId) && grants.Contains(AbsencePermissions.Approve))
        )
            throw new AbsenceNotFoundException();

        return ToDetail(row);
    }

    private async Task<Guid> GetPersonIdAsync(string slug, CancellationToken cancellationToken) =>
        await db
            .People.Where(person => person.Slug == slug && person.RecordedProfile != null)
            .Select(person => (Guid?)person.Id)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AbsenceNotFoundException();

    private async Task<Subject> GetPersonAsync(Guid id, CancellationToken cancellationToken) =>
        await db
            .People.Where(person => person.Id == id && person.RecordedProfile != null)
            .Select(person => new Subject(
                person.Id,
                person.LinkedUserId,
                person.ResponsibleHrUserIds
            ))
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AbsenceNotFoundException();

    private async Task<Guid> GetAbsencePersonIdAsync(
        Guid id,
        CancellationToken cancellationToken
    ) =>
        await db
            .Absences.Where(row => row.Id == id)
            .Select(row => (Guid?)row.PersonId)
            .SingleOrDefaultAsync(cancellationToken)
        ?? throw new AbsenceNotFoundException();

    private async Task<AbsenceRecord> GetRowAsync(Guid id, CancellationToken cancellationToken) =>
        await db.Absences.SingleOrDefaultAsync(row => row.Id == id, cancellationToken)
        ?? throw new AbsenceNotFoundException();

    private bool CanWorkFor(Subject person, IReadOnlyList<string> grants) =>
        person.LinkedUserId == UserId
        || (person.HrUserIds.Contains(UserId) && grants.Contains(AbsencePermissions.Coordinate));

    // Serializes participant changes with trusted account/HR association updates before a write.
    private Task<int> LockPersonAsync(Guid personId, CancellationToken cancellationToken) =>
        db.Database.ExecuteSqlInterpolatedAsync(
            $"SELECT 1 FROM personnel.people WHERE \"OrganizationId\" = {db.RequiredOrganization} AND \"Id\" = {personId} FOR UPDATE",
            cancellationToken
        );

    private static AbsenceDetail ToDetail(AbsenceRecord row) =>
        new(
            row.Id,
            row.PersonId,
            row.Kind,
            row.Status,
            new(row.Period.StartOn, row.Period.EndOn, row.Period.Hours),
            row.IsPaid,
            row.Approvers.ToArray(),
            row.Approvals.ToArray(),
            row.CoveringUserId,
            row.CoverageDecision,
            row.Version,
            row.Description,
            row.Kind == AbsenceKind.Leave ? row.Decisions : null
        );

    private async Task<AbsenceDetail> SaveAsync(
        AbsenceRecord row,
        string action,
        CancellationToken cancellationToken
    )
    {
        var now = clock.GetUtcNow();
        var detail = ToDetail(row);

        // Keep private free text on the access-checked absence record.
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "personnel",
                action,
                "absence",
                row.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    detail with
                    {
                        Description = null,
                        ApprovalDecisions = null,
                    }
                ),
                tenantKey: row.OrganizationId.ToString("D")
            )
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new PersonnelConflictException();
        }

        if (row.Kind == AbsenceKind.Leave)
        {
            var entry = new LeaveReportingChange(
                row.Id,
                row.PersonId,
                row.Status,
                row.Period.StartOn,
                row.Period.EndOn!.Value,
                row.Period.Hours,
                row.IsPaid,
                row.Version
            );
            foreach (var sink in leaveReporting)
                await sink.RecordAsync(entry, cancellationToken);
        }

        return detail;
    }

    private sealed record Subject(Guid Id, Guid? LinkedUserId, Guid[] HrUserIds);
}
