using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed partial class BusinessRoles(
    IDbContextFactory<AccessDbContext> contexts,
    AccessAuthorization authorization,
    IActorContextAccessor actors,
    TimeProvider clock,
    IOptions<BusinessPermissionCatalog> permissions
) : IBusinessRoles
{
    private readonly HashSet<string> catalog = permissions
        .Value.Definitions.Select(x => x.Key)
        .ToHashSet(StringComparer.Ordinal);

    public async Task<BusinessRole> CreateAsync(
        CreateBusinessRole request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var admin = await authorization.RequireGrantAdministratorAsync(db, cancellationToken);
        var (name, keys) = Validate(request.Name, request.Permissions);
        var stem = NonAddressCharacters().Replace(name.ToLowerInvariant(), "-").Trim('-');
        if (stem.Length == 0)
            stem = "role";
        var row = new BusinessRoleRow
        {
            OrganizationId = admin.OrganizationId,
            Id = Guid.CreateVersion7(clock.GetUtcNow()),
            Slug =
                stem[..Math.Min(stem.Length, 90)].TrimEnd('-')
                + "-"
                + Convert.ToHexStringLower(RandomNumberGenerator.GetBytes(6)),
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Permissions = keys,
        };
        db.BusinessRoles.Add(row);
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            row.Id,
            row.OrganizationId,
            new BusinessRoleCreatedV1(row.Version, row.Id, row.Name, row.Permissions)
        );
        await SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(row);
    }

    public async Task<BusinessRole> UpdateAsync(
        string slug,
        UpdateBusinessRole request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var admin = await authorization.RequireGrantAdministratorAsync(db, cancellationToken);
        var (name, keys) = Validate(request.Name, request.Permissions);
        var row = await GetRequiredRoleAsync(db, admin.OrganizationId, slug, cancellationToken);
        if (row.Version != request.ExpectedVersion)
            throw new AccessConflictException();
        if (
            row.Name == name
            && row.Permissions.SequenceEqual(keys)
            && row.IsActive == request.IsActive
        )
            return Summary(row);

        row.Name = name;
        row.NormalizedName = name.ToUpperInvariant();
        row.Permissions = keys;
        row.IsActive = request.IsActive;
        row.Version++;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            row.Id,
            row.OrganizationId,
            new BusinessRoleChangedV1(row.Version, row.Id, row.Name, row.Permissions, row.IsActive)
        );
        await SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Summary(row);
    }

    public async Task<BusinessRoleMembership> ChangeMemberAsync(
        string slug,
        Guid userId,
        ChangeBusinessRoleMembership request,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var admin = await authorization.RequireGrantAdministratorAsync(db, cancellationToken);
        var role = await GetRequiredRoleAsync(db, admin.OrganizationId, slug, cancellationToken);
        var target = await MembershipQueries.FindTargetWithActorLockAsync(
            db,
            admin,
            userId,
            cancellationToken
        );
        await authorization.RequireGrantAdministratorAsync(db, cancellationToken);
        if (target is null)
            throw new AccessDeniedException();
        if (request.IsAssigned && (!target.IsActiveAt(clock.GetUtcNow()) || !role.IsActive))
            throw new AccessValidationException("role.assignment-unavailable");
        var row = await db.BusinessRoleMemberships.SingleOrDefaultAsync(
            x =>
                x.OrganizationId == admin.OrganizationId
                && x.RoleId == role.Id
                && x.UserId == userId,
            cancellationToken
        );
        if ((row?.Version ?? 0) != request.ExpectedVersion)
            throw new AccessConflictException();
        if (row is null)
        {
            if (!request.IsAssigned)
                return new(role.Id, userId, false, 0);
            row = new BusinessRoleMembershipRow
            {
                OrganizationId = admin.OrganizationId,
                RoleId = role.Id,
                UserId = userId,
            };
            db.BusinessRoleMemberships.Add(row);
        }
        else if (row.IsAssigned == request.IsAssigned)
            return new(role.Id, userId, row.IsAssigned, row.Version);
        else
            row.Version++;

        row.IsAssigned = request.IsAssigned;
        AccessAudit.Stage(
            db,
            actors.Current,
            clock,
            role.Id,
            admin.OrganizationId,
            new BusinessRoleMemberChangedV1(row.Version, role.Id, role.Name, userId, row.IsAssigned)
        );
        await SaveChangesAsync(db, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return new(role.Id, userId, row.IsAssigned, row.Version);
    }

    private (string Name, string[] Permissions) Validate(string name, string[] keys)
    {
        name = name.Trim();
        if (name.Length is < 1 or > 100 || keys.Any(x => !catalog.Contains(x)))
            throw new AccessValidationException("role.invalid");
        return (
            name,
            keys.Distinct(StringComparer.Ordinal).Order(StringComparer.Ordinal).ToArray()
        );
    }

    private static async Task<BusinessRoleRow> GetRequiredRoleAsync(
        AccessDbContext db,
        Guid organization,
        string slug,
        CancellationToken cancellationToken
    ) =>
        await db.BusinessRoles.SingleOrDefaultAsync(
            x => x.OrganizationId == organization && x.Slug == slug,
            cancellationToken
        ) ?? throw new AccessDeniedException();

    private static async Task SaveChangesAsync(
        AccessDbContext db,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            throw new AccessConflictException();
        }
        catch (DbUpdateException error)
            when (error.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            throw new AccessConflictException();
        }
    }

    internal static BusinessRole Summary(BusinessRoleRow row) =>
        new(row.Id, row.Slug, row.Name, row.Permissions, row.IsActive, row.Version);

    [GeneratedRegex("[^a-z0-9]+", RegexOptions.CultureInvariant)]
    private static partial Regex NonAddressCharacters();
}
