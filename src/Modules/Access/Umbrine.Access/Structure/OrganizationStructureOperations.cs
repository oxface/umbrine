using System.Data;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access.Structure;

internal sealed partial class OrganizationStructureOperations(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    IBusinessPermissions permissions,
    IEnumerable<IUnitLeadDirectory> leadDirectories,
    IEnumerable<IOrganizationStructureRetirementCheck> retirementChecks,
    IActorContextAccessor actors,
    TimeProvider clock
)
    : IOrganizationStructure,
        IOrganizationUnitLeads,
        IOrganizationStructureBaselineImport,
        IImportedStructureDefinitions
{
    public async Task<OrganizationStructureWorkspace> GetAsync(CancellationToken cancellationToken)
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await using var snapshot = await db.Database.BeginTransactionAsync(
            IsolationLevel.RepeatableRead,
            cancellationToken
        );
        var today = await TodayAsync(
            db,
            member.OrganizationId,
            clock.GetUtcNow(),
            cancellationToken
        );
        var structure = await Structure(db)
            .AsNoTracking()
            .SingleOrDefaultAsync(
                row => row.OrganizationId == member.OrganizationId,
                cancellationToken
            );

        await snapshot.CommitAsync(cancellationToken);
        return structure?.ToWorkspace(today) ?? new(0, [], today, []);
    }

    public Task<OrganizationStructureWorkspace> CreateAsync(
        CreateStructureDefinition request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            OrganizationStructurePermissions.Manage,
            (structure, _, _) => structure.Create(request),
            cancellationToken
        );

    public Task<OrganizationStructureWorkspace> ReviseAsync(
        Guid id,
        ReviseStructureDefinition request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            OrganizationStructurePermissions.Manage,
            (structure, _, _) => structure.Revise(id, request),
            cancellationToken
        );

    public Task<OrganizationStructureWorkspace> ArchiveAsync(
        Guid id,
        ArchiveStructureDefinition request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            OrganizationStructurePermissions.Manage,
            (structure, today, at) => structure.Archive(id, request.ExpectedVersion, today, at),
            cancellationToken,
            definitionToRetire: id
        );

    public async Task<IReadOnlyList<UnitLeadCandidate>> ListCandidatesAsync(
        CancellationToken cancellationToken
    )
    {
        await RequirePermissionAsync(
            OrganizationStructurePermissions.AssignUnitLeads,
            cancellationToken
        );
        return leadDirectories.SingleOrDefault() is { } directory
            ? await directory.ListEligibleAsync(cancellationToken)
            : [];
    }

    public async Task<OrganizationStructureWorkspace> ScheduleAsync(
        Guid unitId,
        ScheduleUnitLead request,
        CancellationToken cancellationToken
    )
    {
        var candidates = await ListCandidatesAsync(cancellationToken);
        var person =
            candidates.SingleOrDefault(item => item.Id == request.PersonId)
            ?? throw new AccessValidationException("organization.structure.lead-person-required");

        return await ChangeAsync(
            OrganizationStructurePermissions.AssignUnitLeads,
            (structure, today, _) => structure.ScheduleLead(unitId, person, request, today),
            cancellationToken
        );
    }

    public Task<OrganizationStructureWorkspace> EndAsync(
        Guid unitId,
        Guid assignmentId,
        EndUnitLead request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            OrganizationStructurePermissions.AssignUnitLeads,
            (structure, today, _) => structure.EndLead(unitId, assignmentId, request, today),
            cancellationToken
        );

    public Task<OrganizationStructureWorkspace> CancelAsync(
        Guid unitId,
        Guid assignmentId,
        CancelScheduledUnitLead request,
        CancellationToken cancellationToken
    ) =>
        ChangeAsync(
            OrganizationStructurePermissions.AssignUnitLeads,
            (structure, today, at) =>
                structure.CancelLead(unitId, assignmentId, request.ExpectedVersion, today, at),
            cancellationToken
        );

    private async Task<OrganizationStructureWorkspace> ChangeAsync(
        string permission,
        Func<OrganizationStructure, DateOnly, DateTimeOffset, AccessHistoryDetails?> change,
        CancellationToken cancellationToken,
        Guid? definitionToRetire = null
    )
    {
        await RequirePermissionAsync(permission, cancellationToken);
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var member = await authorization.RequireMemberAsync(db, cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        if (definitionToRetire is not null)
        {
            var key = OrganizationStructureChangeLock.KeyFor(member.OrganizationId);
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT pg_advisory_xact_lock(hashtextextended({key}, 0))",
                cancellationToken
            );
        }

        var at = clock.GetUtcNow();
        var today = await TodayAsync(db, member.OrganizationId, at, cancellationToken);
        var structure = await Structure(db)
            .SingleOrDefaultAsync(
                row => row.OrganizationId == member.OrganizationId,
                cancellationToken
            );
        if (structure is null)
        {
            structure = new(member.OrganizationId);
            db.OrganizationStructures.Add(structure);
        }

        var audit = change(structure, today, at);
        if (audit is null)
            return structure.ToWorkspace(today);

        if (definitionToRetire is { } retiring)
        {
            foreach (var check in retirementChecks)
                await check.EnsureCanRetireAsync(retiring, today, cancellationToken);
        }

        var subject = audit switch
        {
            OrganizationStructureChangedV1 definition => definition.After.Id,
            OrganizationUnitLeadChangedV1 lead => lead.Unit.Id,
            _ => throw new InvalidOperationException("Unexpected organization structure change."),
        };
        AccessAudit.Stage(db, actors.Current, clock, subject, member.OrganizationId, audit);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException
                    {
                        SqlState: PostgresErrorCodes.UniqueViolation,
                        ConstraintName: "PK_organization_structures",
                    }
            )
        {
            throw new AccessConflictException();
        }

        return structure.ToWorkspace(today);
    }

    private async Task RequirePermissionAsync(
        string permission,
        CancellationToken cancellationToken
    )
    {
        if (!await permissions.IsAllowedAsync(permission, cancellationToken))
            throw new AccessDeniedException();
    }

    private static IQueryable<OrganizationStructure> Structure(AccessDbContext db) =>
        db
            .OrganizationStructures.Include(row => row.Definitions)
            .Include(row => row.UnitLeads)
            .AsSplitQuery();

    private static async Task<DateOnly> TodayAsync(
        AccessDbContext db,
        Guid organizationId,
        DateTimeOffset at,
        CancellationToken cancellationToken
    )
    {
        var timeZone = await db
            .Organizations.Where(row => row.Id == organizationId)
            .Select(row => row.TimeZoneId)
            .SingleAsync(cancellationToken);

        return DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeBySystemTimeZoneId(at, timeZone).DateTime
        );
    }
}
