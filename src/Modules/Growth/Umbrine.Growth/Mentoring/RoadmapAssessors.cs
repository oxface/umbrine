namespace Umbrine.Growth.Mentoring;

internal sealed class RoadmapAssessorSetRow
{
    public Guid OrganizationId { get; set; }
    public Guid RoadmapId { get; set; }
    public long Version { get; set; }
    public List<RoadmapAssessorRow> Assessors { get; set; } = [];
}

internal sealed class RoadmapAssessorRow
{
    public Guid OrganizationId { get; set; }
    public Guid RoadmapId { get; set; }
    public Guid UserId { get; set; }
    public Guid PersonId { get; set; }
    public string DisplayName { get; set; } = "";
}
