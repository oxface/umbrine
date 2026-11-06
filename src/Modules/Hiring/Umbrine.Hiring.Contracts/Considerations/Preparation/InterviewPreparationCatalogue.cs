using Umbrine.Contracts;
using Umbrine.Hiring.Contracts.InterviewContent;

namespace Umbrine.Hiring.Contracts.Considerations.Preparation;

public sealed record PreparationMaterialEligibility(
    string SectionKey,
    IReadOnlyList<Guid> PersonIds
);

public sealed record PreparationCatalogueItem(
    PreparationMaterial Material,
    InterviewContentDraft Content,
    IReadOnlyList<PreparationMaterialEligibility> EligibleFor
);

public sealed record PreparationMaterialPage(
    PagedResult<PreparationMaterial> Page,
    int KnownMinutes,
    int UnknownDurations
);
