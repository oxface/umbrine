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
    internal const string OvertimeApproverConfigured = "projects.overtime-approver.configured";
    internal const string TimeReportReviewerConfigured = "projects.time-report-reviewer.configured";

    internal async Task SaveAsync<T>(
        string action,
        string subject,
        Guid id,
        T detail,
        CancellationToken cancellationToken,
        Guid? occurrenceId = null
    )
    {
        await using var transaction = db.Database.CurrentTransaction is null
            ? await db.Database.BeginTransactionAsync(cancellationToken)
            : null;
        Stage(action, subject, id, detail, occurrenceId);
        await db.SaveChangesAsync(cancellationToken);
        if (transaction is not null)
            await transaction.CommitAsync(cancellationToken);
    }

    /// <summary>Stages audit history inside an existing caller-owned write transaction.</summary>
    internal void Stage<T>(
        string action,
        string subject,
        Guid id,
        T detail,
        Guid? occurrenceId = null
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<ProjectsDbContext>(db).Stage(
            new AuditEntry(
                occurrenceId ?? Guid.CreateVersion7(now),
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
    }
}
