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
        var now = clock.GetUtcNow();
        // A changed address keeps its start; only a first or restored address starts email coverage.
        await db
            .Accounts.Where(x => x.Id == userId && x.VerifiedNotificationEmail != address)
            .ExecuteUpdateAsync(
                update =>
                    update
                        .SetProperty(x => x.VerifiedNotificationEmail, address)
                        .SetProperty(
                            x => x.NotificationEmailSince,
                            x =>
                                address == null ? null
                                : x.VerifiedNotificationEmail == null ? now
                                : x.NotificationEmailSince
                        ),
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

    public async Task<NotificationEmailTarget?> FindEmailTargetAsync(
        Guid organizationId,
        Guid userId,
        CancellationToken cancellationToken
    )
    {
        await using var db = await contexts.CreateDbContextAsync(cancellationToken);
        var disabled = WorkflowEmailPreferences.EmailDisabledUsers(db, organizationId);
        var suspended = db.SuspendedOrganizations();
        var active = db.Memberships.AsNoTracking().ActiveAt(clock.GetUtcNow());
        var preferences = db.Set<WorkflowEmailPreferenceRow>().AsNoTracking();
        var target = await (
            from member in active
            join account in db.Accounts.AsNoTracking() on member.UserId equals account.Id
            where
                member.OrganizationId == organizationId
                && member.UserId == userId
                && account.VerifiedNotificationEmail != null
                && !suspended.Contains(organizationId)
                && !disabled.Contains(userId)
            select new
            {
                Address = account.VerifiedNotificationEmail,
                // PostgreSQL GREATEST ignores the unset boundaries; admission is always present.
                EmailSince = EF.Functions.Greatest(
                    (DateTimeOffset?)member.AdmittedAt,
                    member.ReadmittedAt,
                    account.NotificationEmailSince,
                    preferences
                        .Where(row => row.OrganizationId == organizationId && row.UserId == userId)
                        .Select(row => row.EmailEnabledSince)
                        .FirstOrDefault()
                ),
            }
        ).SingleOrDefaultAsync(cancellationToken);
        return target is { Address: { } address, EmailSince: { } since }
            ? new(address, since)
            : null;
    }
}
