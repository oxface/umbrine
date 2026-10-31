using System.Text.Json;
using Gloaming.ActorIdentity;
using Gloaming.Auditing.EntityFrameworkCore;
using Umbrine.Hiring.Persistence;

namespace Umbrine.Hiring.Criteria;

/// <summary>Stages versioned criterion revision snapshots and proposal provenance in the caller's transaction.</summary>
internal sealed class CriterionAudit(
    HiringDbContext db,
    IActorContextAccessor actors,
    TimeProvider clock
)
{
    internal void StageRevisionChange(
        AssessmentCriterion criterion,
        string action,
        CriterionRevisionRow revision,
        Guid? proposalSource = null
    )
    {
        var now = clock.GetUtcNow();
        new EfAudit<HiringDbContext>(db).Stage(
            new AuditEntry(
                Guid.CreateVersion7(now),
                now,
                actors.Current,
                "hiring",
                action,
                "criterion",
                criterion.Id.ToString("D"),
                "accepted",
                1,
                JsonSerializer.SerializeToElement(
                    new
                    {
                        criterion.Version,
                        Revision = revision.ToDetail(),
                        ProposalSource = proposalSource,
                    }
                ),
                tenantKey: criterion.OrganizationId.ToString("D")
            )
        );
    }
}
