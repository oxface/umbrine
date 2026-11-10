using Umbrine.Hiring.Contracts.Criteria;
using Umbrine.Hiring.Contracts.InterviewMethods;

namespace Umbrine.Hiring.InterviewMethods;

internal static class InterviewMethodRules
{
    internal static void Validate(SaveInterviewMethod request, long version)
    {
        if (request.ExpectedVersion != version)
            throw new HiringConflictException();
        if (request.Instructions is null || request.Instructions.Length > 16000)
            throw new HiringValidationException("hiring.methods.invalid");
    }
}

internal sealed class OrganizationInterviewMethod
{
    public Guid OrganizationId { get; private set; }
    public long Version { get; private set; }
    public string Instructions { get; private set; } = "";

    internal static OrganizationInterviewMethod Create(Guid organizationId) =>
        new() { OrganizationId = organizationId };

    internal void Change(SaveInterviewMethod request)
    {
        InterviewMethodRules.Validate(request, Version);
        Instructions = request.Instructions;
        Version++;
    }
}

internal sealed class PersonalInterviewMethod
{
    public Guid OrganizationId { get; private set; }
    public Guid OwnerId { get; private set; }
    public long Version { get; private set; }
    public string Instructions { get; private set; } = "";

    internal static PersonalInterviewMethod Create(Guid organizationId, Guid ownerId) =>
        new() { OrganizationId = organizationId, OwnerId = ownerId };

    internal void Change(SaveInterviewMethod request)
    {
        InterviewMethodRules.Validate(request, Version);
        Instructions = request.Instructions;
        Version++;
    }
}
