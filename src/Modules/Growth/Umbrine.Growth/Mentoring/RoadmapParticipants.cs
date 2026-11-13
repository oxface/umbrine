using Umbrine.Growth.Contracts;

namespace Umbrine.Growth.Mentoring;

internal sealed class RoadmapParticipants
{
    public Guid OrganizationId { get; private set; }
    public Guid PersonId { get; private set; }
    public long Version { get; private set; }
    public List<RoadmapParticipantRow> Participants { get; private set; } = [];

    internal static RoadmapParticipants Create(Guid organizationId, Guid personId) =>
        new() { OrganizationId = organizationId, PersonId = personId };

    internal void EnsureVersion(long expectedVersion)
    {
        if (Version != expectedVersion)
            throw new GrowthConflictException();
    }

    internal void Add(
        Guid userId,
        Guid participantPersonId,
        string name,
        RoadmapParticipantKind kind
    )
    {
        Participants.Add(
            new()
            {
                OrganizationId = OrganizationId,
                PersonId = PersonId,
                UserId = userId,
                ParticipantPersonId = participantPersonId,
                DisplayName = name,
                Kind = kind,
            }
        );
        Version++;
    }

    internal void Remove(RoadmapParticipantRow participant)
    {
        Participants.Remove(participant);
        Version++;
    }
}

internal sealed class RoadmapParticipantRow
{
    public Guid OrganizationId { get; set; }
    public Guid PersonId { get; set; }
    public Guid UserId { get; set; }
    public Guid ParticipantPersonId { get; set; }
    public string DisplayName { get; set; } = "";
    public RoadmapParticipantKind Kind { get; set; }
}
