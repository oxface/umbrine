using Gloaming.ActorIdentity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class AccountDirectory(
    IDbContextFactory<AccessDbContext> contexts,
    TimeProvider clock
) : IAccountDirectory
{
    public async Task<ApplicationUser> FindOrRegisterAsync(
        ExternalIdentity identity,
        string? displayName,
        CancellationToken cancellationToken
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(identity.Issuer);
        ArgumentException.ThrowIfNullOrWhiteSpace(identity.Subject);
        if (identity.Issuer.Length > 1024 || identity.Subject.Length > 255)
            throw new AccessValidationException("The external identity is not supported.");
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var existing = await FindAsync(db, identity, cancellationToken);
        if (existing is not null)
            return existing;
        var user = new AccountRow
        {
            Id = Guid.CreateVersion7(),
            DisplayName = string.IsNullOrWhiteSpace(displayName)
                ? "Umbrine member"
                : displayName.Trim()[..Math.Min(displayName.Trim().Length, 200)],
        };
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        db.Accounts.Add(user);
        db.Identities.Add(
            new ExternalIdentityRow
            {
                Issuer = identity.Issuer,
                Subject = identity.Subject,
                UserId = user.Id,
            }
        );
        AccessAudit.Stage(
            db,
            new ActorContext(Actor.Human(new ActorId(user.Id.ToString("D")))),
            clock,
            "account.registered",
            user.Id,
            null,
            1
        );
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return new ApplicationUser(user.Id, user.DisplayName);
        }
        catch (DbUpdateException exception)
            when (exception.InnerException
                    is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation }
            )
        {
            await transaction.RollbackAsync(cancellationToken);
            await using var fresh = await contexts.CreateDbContextAsync(cancellationToken);
            return await FindAsync(fresh, identity, cancellationToken)
                ?? throw new AccessConflictException();
        }
    }

    private static Task<ApplicationUser?> FindAsync(
        AccessDbContext db,
        ExternalIdentity identity,
        CancellationToken cancellationToken
    ) =>
        (
            from mapping in db.Identities.AsNoTracking()
            join user in db.Accounts.AsNoTracking() on mapping.UserId equals user.Id
            where mapping.Issuer == identity.Issuer && mapping.Subject == identity.Subject
            select new ApplicationUser(user.Id, user.DisplayName)
        ).SingleOrDefaultAsync(cancellationToken);
}
