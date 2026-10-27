using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Access.Persistence;

namespace Umbrine.Access;

internal static class AccessAudit
{
    internal static void Stage(
        AccessDbContext db,
        ActorContext actor,
        TimeProvider clock,
        string action,
        Guid subject,
        Guid? organizationId,
        long version,
        string? name = null,
        Guid? memberUserId = null,
        bool? isActive = null,
        bool? canAdminister = null,
        bool? canManageBusinessGrants = null,
        string? slug = null,
        string? previousSlug = null
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<AccessDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actor,
                "access",
                action,
                action.StartsWith("membership.", StringComparison.Ordinal) ? "membership"
                    : action.StartsWith("account.", StringComparison.Ordinal) ? "account"
                    : "organization",
                subject.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new HistoryDetailsV1(
                        version,
                        name,
                        memberUserId,
                        isActive,
                        canAdminister,
                        canManageBusinessGrants,
                        slug,
                        previousSlug
                    )
                ),
                tenantKey: organizationId?.ToString("D")
            )
        );
    }

    internal sealed record HistoryDetailsV1(
        long Version,
        string? Name,
        Guid? MemberUserId,
        bool? IsActive,
        bool? CanAdminister,
        bool? CanManageBusinessGrants,
        string? Slug = null,
        string? PreviousSlug = null
    );
}
