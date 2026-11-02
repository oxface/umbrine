using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.Interviewers;

namespace Umbrine.Hiring.Interviewers;

internal sealed class OpeningInterviewerPool
{
    public Guid OrganizationId { get; private set; }
    public Guid OpeningId { get; private set; }
    public long Version { get; private set; }
    private Guid[] personIds = [];

    public IReadOnlyList<Guid> PersonIds => Array.AsReadOnly(personIds);

    internal static OpeningInterviewerPool Create(Guid organizationId, Guid openingId) =>
        new() { OrganizationId = organizationId, OpeningId = openingId };

    internal void ReplaceMembers(SaveOpeningInterviewerPool request)
    {
        if (Version != request.ExpectedVersion)
            throw new HiringConflictException();
        Validate(request);
        personIds = request.PersonIds.Order().ToArray();
        Version++;
    }

    internal static void Validate(SaveOpeningInterviewerPool request)
    {
        if (
            request.PersonIds is null
            || request.PersonIds.Count > 500
            || request.PersonIds.Any(x => x == Guid.Empty)
            || request.PersonIds.Distinct().Count() != request.PersonIds.Count
        )
            throw new HiringValidationException("hiring.interviewer.pool-invalid");
    }
}
