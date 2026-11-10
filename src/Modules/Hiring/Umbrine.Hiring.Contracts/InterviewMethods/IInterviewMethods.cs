namespace Umbrine.Hiring.Contracts.InterviewMethods;

public sealed record InterviewMethodProfile(long Version, string Instructions, bool CanEdit);

public sealed record SaveInterviewMethod(long ExpectedVersion, string Instructions);

/// <summary>Authorized drafting preferences; personal instructions belong only to the current author.</summary>
public sealed record InterviewMethodContext(
    string OrganizationInstructions,
    string PersonalInstructions
);

/// <summary>Organization interview guidance and the current human's private method within that organization.</summary>
/// <remarks>Reading and personal editing require interview-content viewing. Organization editing requires
/// content maintenance. All changes use optimistic versions and attributable audit. No operation reads
/// another human's personal method. Methods guide authoring; they do not change permissions, source
/// eligibility, blueprint budgets or the shared library without explicit adoption.</remarks>
public interface IInterviewMethods
{
    Task<InterviewMethodProfile> GetOrganizationAsync(CancellationToken cancellationToken);
    Task<InterviewMethodProfile> GetPersonalAsync(CancellationToken cancellationToken);
    Task<InterviewMethodProfile> SaveOrganizationAsync(
        SaveInterviewMethod request,
        CancellationToken cancellationToken
    );
    Task<InterviewMethodProfile> SavePersonalAsync(
        SaveInterviewMethod request,
        CancellationToken cancellationToken
    );
    Task<InterviewMethodContext> GetContextAsync(CancellationToken cancellationToken);
}
