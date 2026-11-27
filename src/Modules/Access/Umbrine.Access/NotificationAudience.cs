using System.Net.Mail;
using Microsoft.EntityFrameworkCore;
using Umbrine.Access.Availability;
using Umbrine.Access.Contracts;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal sealed class NotificationAudience(
    IDbContextFactory<AccessDbContext> contexts,
    TimeProvider clock
) : INotificationAudience
{
    public async Task RecordVerifiedEmailAsync(
        Guid userId,
        string? verifiedEmail,
        CancellationToken cancellationToken
    )
    {
        var address =
            MailAddress.TryCreate(verifiedEmail, out var parsed) && parsed.Address.Length <= 320
                ? parsed.Address
                : null;
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        await db
            .Accounts.Where(x => x.Id == userId && x.VerifiedNotificationEmail != address)
            .ExecuteUpdateAsync(
                update => update.SetProperty(x => x.VerifiedNotificationEmail, address),
                cancellationToken
            );
    }

    public async Task<IReadOnlyList<NotificationOrganization>> ListOrganizationsAsync(
        Guid afterId,
        int limit,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var suspended = db.SuspendedOrganizations();
        return await db
            .Organizations.AsNoTracking()
            .Where(x => x.Id.CompareTo(afterId) > 0 && !suspended.Contains(x.Id))
            .OrderBy(x => x.Id)
            .Take(limit)
            .Select(x => new NotificationOrganization(x.Id, x.Slug, x.Name))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<NotificationRecipient>> ListRecipientsAsync(
        Guid organizationId,
        string permission,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var eligible = BusinessPermissions.EligibleMembers(
            db,
            organizationId,
            permission,
            clock.GetUtcNow()
        );
        return await db
            .Accounts.AsNoTracking()
            .Where(x => x.VerifiedNotificationEmail != null && eligible.Contains(x.Id))
            .OrderBy(x => x.Id)
            .Select(x => new NotificationRecipient(x.Id))
            .ToArrayAsync(cancellationToken);
    }

    public async Task<string?> FindVerifiedEmailAsync(
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        return await db
            .Accounts.AsNoTracking()
            .Where(x => x.Id == userId)
            .Select(x => x.VerifiedNotificationEmail)
            .SingleOrDefaultAsync(cancellationToken);
    }
}
