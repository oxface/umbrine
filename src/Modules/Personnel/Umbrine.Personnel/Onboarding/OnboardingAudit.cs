using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Personnel.Persistence;

namespace Umbrine.Personnel.Onboarding;

internal sealed class OnboardingAudit(
    PersonnelDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal const string CaseSubject = "onboarding-case";
    internal const string PresetSubject = "onboarding-preset";

    internal sealed record Details(
        string? Activity = null,
        string? Note = null,
        Guid? SourcePeriodId = null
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
