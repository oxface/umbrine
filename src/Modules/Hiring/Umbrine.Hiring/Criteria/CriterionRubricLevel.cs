using Umbrine.Hiring.Contracts.Criteria;

namespace Umbrine.Hiring.Criteria;

internal sealed class CriterionRubricLevel
{
    public Guid OrganizationId { get; private set; }
    public Guid CriterionId { get; private set; }
    public int Revision { get; private set; }
    public string Key { get; private set; } = "";
    public string Label { get; private set; } = "";
    public string Description { get; private set; } = "";
    public int Position { get; private set; }

    internal static CriterionRubricLevel Create(
        Guid organization,
        Guid criterion,
        int revision,
        RubricLevelDraft content,
        int position
    ) =>
        new()
        {
            OrganizationId = organization,
            CriterionId = criterion,
            Revision = revision,
            Key = content.Key,
            Label = content.Label,
            Description = content.Description,
            Position = position,
        };
}
