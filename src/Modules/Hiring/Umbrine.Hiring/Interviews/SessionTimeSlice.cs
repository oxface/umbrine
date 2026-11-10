namespace Umbrine.Hiring.Interviews;

/// <summary>An organizer-selected, server-timed interval; navigation alone never creates an interval.</summary>
internal sealed class SessionTimeSlice
{
    public Guid OrganizationId { get; private set; }
    public Guid SessionId { get; private set; }
    public Guid Id { get; private set; }
    public string SectionKey { get; private set; } = "";
    public string? MaterialSlug { get; private set; }
    public DateTimeOffset StartedAt { get; private set; }
    public DateTimeOffset? EndedAt { get; private set; }

    internal static SessionTimeSlice Start(
        InterviewSession session,
        string sectionKey,
        string? materialSlug,
        DateTimeOffset now
    ) =>
        new()
        {
            OrganizationId = session.OrganizationId,
            SessionId = session.Id,
            Id = Guid.CreateVersion7(now),
            SectionKey = sectionKey,
            MaterialSlug = materialSlug,
            StartedAt = now,
        };

    internal void End(DateTimeOffset now) => EndedAt = now < StartedAt ? StartedAt : now;
}
