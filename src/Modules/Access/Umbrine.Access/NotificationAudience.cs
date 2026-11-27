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
        Guid afterUserId,
        int limit,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var now = clock.GetUtcNow();
        var disabled = WorkflowEmailPreferences.EmailDisabledUsers(db, organizationId);
        return await (
            from member in db.Memberships.AsNoTracking().ActiveAt(now)
            join account in db.Accounts.AsNoTracking() on member.UserId equals account.Id
            where
                member.OrganizationId == organizationId
                && member.UserId.CompareTo(afterUserId) > 0
                && account.VerifiedNotificationEmail != null
                && !disabled.Contains(account.Id)
            orderby member.UserId
            select new NotificationRecipient(member.UserId)
        )
            .Take(limit)
            .ToArrayAsync(cancellationToken);
    }

    public async Task<string?> FindVerifiedEmailAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var disabled = WorkflowEmailPreferences.EmailDisabledUsers(db, organizationId);
        var suspended = db.SuspendedOrganizations();
        var active = db.Memberships.AsNoTracking().ActiveAt(clock.GetUtcNow());
        return await (
            from member in active
            join account in db.Accounts.AsNoTracking() on member.UserId equals account.Id
            where
                member.OrganizationId == organizationId
                && member.UserId == userId
                && !suspended.Contains(organizationId)
                && !disabled.Contains(userId)
            select account.VerifiedNotificationEmail
        ).SingleOrDefaultAsync(cancellationToken);
    }
}
