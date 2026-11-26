using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Personnel.Contracts;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Checklists;

internal sealed class ChecklistAudit(
    PersonnelDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal static string CaseSubject(ChecklistPurpose purpose) => $"{purpose.AuditPrefix()}-case";

    internal static string PresetSubject(ChecklistPurpose purpose) =>
        $"{purpose.AuditPrefix()}-preset";

    internal sealed record Details(
        string? Activity = null,
        string? Note = null,
        Guid? SourcePeriodId = null,
        DateOnly? PreviousDate = null,
        DateOnly? NewDate = null,
        IReadOnlyList<ChecklistDeadlineChange>? DeadlineChanges = null,
        DateTimeOffset? SuspensionAt = null,
        IReadOnlyList<ChecklistActivity>? ActivitiesBefore = null,
        IReadOnlyList<ChecklistActivity>? ActivitiesAfter = null
    );

    internal void Stage(string subject, Guid id, string action, object details)
    {
        var at = clock.GetUtcNow();
        new EfAudit<PersonnelDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(at),
                at,
                actors.Current,
                "personnel",
                action,
                subject,
                id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(details),
                tenantKey: db.RequiredOrganization.ToString("D")
            )
        );
    }
}
