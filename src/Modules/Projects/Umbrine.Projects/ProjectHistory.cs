using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Projects.Persistence;

namespace Umbrine.Projects;

internal sealed class ProjectHistory(
    ProjectsDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal async Task SaveAsync<T>(
        string action,
        string subject,
        Guid id,
        T detail,
        CancellationToken cancellationToken
    )
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        var now = clock.GetUtcNow();
        new EfAudit<ProjectsDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "projects",
                action,
                subject,
                id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(detail),
                tenantKey: db.OrganizationId.ToString("D")
            )
        );
        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }
}
