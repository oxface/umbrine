using System.Text.Json.Serialization;
using Umbrine.Contracts;

namespace Umbrine.Growth.Contracts;

[JsonConverter(typeof(JsonStringEnumConverter<GrowthInboxAction>))]
public enum GrowthInboxAction
{
    ReviewAgreement = 1,
    ReviewClaim = 2,
    ReviseClaim = 3,
    AssessPerformance = 4,
    ReviewObjectiveCancellation = 5,
    PreparePerformanceReview = 6,
}

public sealed record GrowthInboxItem(
    Guid Id,
    GrowthInboxAction Action,
    string Title,
    string DisplayName,
    string? ObjectiveSlug,
    AssessmentInboxSummary? Assessment,
    ReviewPreparationInboxSummary? Preparation = null
);

public sealed record AssessmentInboxSummary(
    Guid ReviewId,
    string StageName,
    bool NeedsRevision,
    DateOnly? DueOn,
    int SkillCount,
    int RecordedCount
);

/// <summary>Lists the current member's pending Growth work within the admitted organization.</summary>
/// <remarks>Growth reevaluates assignment and permissions on each read. Opening and acting on
/// an item still use the corresponding Growth operation.</remarks>
public interface IMyGrowthInbox
{
    Task<PagedResult<GrowthInboxItem>> ListAsync(
        PageRequest page,
        CancellationToken cancellationToken
    );
}
