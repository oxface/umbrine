namespace Umbrine.Hiring.Openings;

/// <summary>A tenant-scoped, permanently reserved code alias; changing/clearing a code never retargets old links.</summary>
internal sealed class OpeningAddress
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public string Slug { get; private set; } = "";

    internal static OpeningAddress Create(Guid organizationId, Guid openingId, string slug) =>
        new()
        {
            OrganizationId = organizationId,
            OpeningId = openingId,
            Slug = slug,
        };
}
